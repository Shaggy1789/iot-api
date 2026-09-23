using System.Diagnostics;
using Microsoft.Extensions.Logging;
using SIGMA_TI_API.Application.DTOs.AuditLogs;
using SIGMA_TI_API.Application.DTOs.Common;
using SIGMA_TI_API.Application.Interfaces;
using SIGMA_TI_API.Application.Monitoring;
using SIGMA_TI_API.Application.Mqtt;
using SIGMA_TI_API.Application.Realtime;
using SIGMA_TI_API.Domain.Entities;

namespace SIGMA_TI_API.Application.Automation;

public sealed class AutomationEngineService : IAutomationEngineService
{
    private readonly IAutomationRuleRepository _ruleRepository;
    private readonly IActuatorRepository _actuatorRepository;
    private readonly IMqttPublisher _mqttPublisher;
    private readonly IAuditLogService _auditLogService;
    private readonly IAlertEngineService? _alertEngineService;
    private readonly IRealtimeEventService? _realtimeEvents;
    private readonly ILogger<AutomationEngineService> _logger;
    private readonly CooldownTracker _cooldownTracker;

    public AutomationEngineService(
        IAutomationRuleRepository ruleRepository,
        IActuatorRepository actuatorRepository,
        IMqttPublisher mqttPublisher,
        IAuditLogService auditLogService,
        ILogger<AutomationEngineService> logger,
        IAlertEngineService? alertEngineService = null,
        IRealtimeEventService? realtimeEvents = null)
    {
        _ruleRepository = ruleRepository;
        _actuatorRepository = actuatorRepository;
        _mqttPublisher = mqttPublisher;
        _auditLogService = auditLogService;
        _alertEngineService = alertEngineService;
        _realtimeEvents = realtimeEvents;
        _logger = logger;
        _cooldownTracker = new CooldownTracker();
    }

    public async Task<EvaluationResult> EvaluateAsync(
        int deviceId,
        int sensorId,
        string sensorType,
        decimal value,
        CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        var result = new EvaluationResult
        {
            Executions = new List<RuleExecutionResult>()
        };

        try
        {
            // Get all active rules for this device
            var allRules = await _ruleRepository.GetAllAsync(cancellationToken);
            var deviceRules = allRules.Where(r => r.IsActive).ToList();

            result.RulesEvaluated = deviceRules.Count;

            if (deviceRules.Count == 0)
            {
                _logger.LogDebug("No active automation rules for device {DeviceId}", deviceId);
                return result;
            }

            foreach (var rule in deviceRules)
            {
                var executionResult = await EvaluateRuleAsync(
                    rule, deviceId, sensorId, sensorType, value, cancellationToken);

                ((List<RuleExecutionResult>)result.Executions).Add(executionResult);

                if (executionResult.Matched)
                {
                    result.RulesMatched++;
                }

                if (executionResult.CommandPublished)
                {
                    result.CommandsPublished++;
                }

                if (executionResult.SkippedCooldown)
                {
                    result.RulesSkippedCooldown++;
                }
            }

            _logger.LogInformation(
                "Automation evaluation completed for device {DeviceId}: {Evaluated} rules evaluated, {Matched} matched, {Published} commands published in {ElapsedMs}ms",
                deviceId, result.RulesEvaluated, result.RulesMatched, result.CommandsPublished, stopwatch.ElapsedMilliseconds);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during automation evaluation for device {DeviceId}", deviceId);
            throw;
        }
    }

    private async Task<RuleExecutionResult> EvaluateRuleAsync(
        AutomationRule rule,
        int deviceId,
        int sensorId,
        string sensorType,
        decimal value,
        CancellationToken cancellationToken)
    {
        var executionResult = new RuleExecutionResult
        {
            RuleId = rule.Id,
            RuleName = rule.Name,
            Matched = false
        };

        try
        {
            // Parse condition
            var condition = ConditionParser.Parse(rule.ConditionExpression);

            // Check if condition field matches the incoming sensor type
            if (!string.Equals(condition.Field, sensorType, StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogDebug(
                    "Rule {RuleId} ('{RuleName}') skipped: condition field '{ConditionField}' does not match sensor type '{SensorType}'",
                    rule.Id, rule.Name, condition.Field, sensorType);
                return executionResult;
            }

            // Evaluate condition
            var matched = ConditionEvaluator.Evaluate(condition, value);

            if (!matched)
            {
                _logger.LogDebug(
                    "Rule {RuleId} ('{RuleName}') condition not met: {Field} {Operator} {ExpectedValue} (actual: {ActualValue})",
                    rule.Id, rule.Name, condition.Field, condition.Operator, condition.Value, value);
                return executionResult;
            }

            executionResult.Matched = true;

            _logger.LogInformation(
                "Rule {RuleId} ('{RuleName}') matched: {Field} {Operator} {ExpectedValue} (actual: {ActualValue})",
                rule.Id, rule.Name, condition.Field, condition.Operator, condition.Value, value);

            // Check cooldown
            var cooldownKey = $"{rule.Id}:{deviceId}";
            if (_cooldownTracker.IsInCooldown(cooldownKey))
            {
                executionResult.SkippedCooldown = true;
                _logger.LogInformation(
                    "Rule {RuleId} ('{RuleName}') skipped due to cooldown",
                    rule.Id, rule.Name);

                await _auditLogService.CreateAsync(new CreateAuditLogRequest
                {
                    UserId = 0,
                    Action = "AutomationRuleSkippedCooldown",
                    EntityType = "AutomationRule",
                    EntityId = rule.Id,
                    Details = $"Rule '{rule.Name}' matched but skipped due to cooldown"
                }, cancellationToken);

                return executionResult;
            }

            // Parse action
            var action = ActionParser.Parse(rule.ActionExpression);

            // Validate actuator exists and belongs to the device
            var actuator = await _actuatorRepository.GetByIdAsync(action.ActuatorId, cancellationToken);
            if (actuator == null)
            {
                executionResult.Error = $"Actuator {action.ActuatorId} not found";
                _logger.LogWarning("Rule {RuleId} ('{RuleName}') failed: actuator {ActuatorId} not found", rule.Id, rule.Name, action.ActuatorId);
                return executionResult;
            }

            if (actuator.DeviceId != deviceId)
            {
                executionResult.Error = $"Actuator {action.ActuatorId} belongs to device {actuator.DeviceId}, not {deviceId}";
                _logger.LogWarning("Rule {RuleId} ('{RuleName}') failed: actuator belongs to different device", rule.Id, rule.Name);
                return executionResult;
            }

            if (!actuator.IsActive)
            {
                executionResult.Error = $"Actuator {action.ActuatorId} is inactive";
                _logger.LogWarning("Rule {RuleId} ('{RuleName}') failed: actuator {ActuatorId} is inactive", rule.Id, rule.Name, action.ActuatorId);
                return executionResult;
            }

            // Generate and publish command
            var commandId = Guid.NewGuid().ToString();
            var commandMessage = new DeviceCommandMessage
            {
                CommandId = commandId,
                DeviceId = deviceId,
                ActuatorId = action.ActuatorId,
                Action = action.Action,
                Parameters = action.Parameters,
                RequestedBy = "AutomationEngine",
                Timestamp = DateTime.UtcNow
            };

            var topic = MqttTopics.Devices.Commands(deviceId);

            try
            {
                await _mqttPublisher.PublishAsync(
                    topic,
                    commandMessage,
                    MqttQoSPolicy.Commands,
                    retain: false,
                    cancellationToken);

                executionResult.CommandPublished = true;
                executionResult.CommandId = commandId;

                // Set cooldown (default 30 seconds if not specified in rule)
                _cooldownTracker.SetCooldown(cooldownKey, TimeSpan.FromSeconds(30));

                _logger.LogInformation(
                    "Rule {RuleId} ('{RuleName}') executed: published command {CommandId} to actuator {ActuatorId} (action: {Action})",
                    rule.Id, rule.Name, commandId, action.ActuatorId, action.Action);

                await _auditLogService.CreateAsync(new CreateAuditLogRequest
                {
                    UserId = 0,
                    Action = "AutomationRuleExecuted",
                    EntityType = "AutomationRule",
                    EntityId = rule.Id,
                    Details = $"Rule '{rule.Name}' executed: published command {commandId} to actuator {action.ActuatorId} (action: {action.Action})"
                }, cancellationToken);

                PublishAutomationEvent(new AutomationEventPayload
                {
                    DeviceId = deviceId,
                    RuleId = rule.Id,
                    RuleName = rule.Name,
                    ActuatorId = action.ActuatorId,
                    Action = action.Action,
                    CommandId = commandId,
                    Success = true
                }, RealtimeEventType.AutomationExecuted);
            }
            catch (Exception ex)
            {
                executionResult.Error = ex.Message;
                _logger.LogError(ex, "Failed to publish command for rule {RuleId} ('{RuleName}')", rule.Id, rule.Name);

                await _auditLogService.CreateAsync(new CreateAuditLogRequest
                {
                    UserId = 0,
                    Action = "AutomationRuleExecutionFailed",
                    EntityType = "AutomationRule",
                    EntityId = rule.Id,
                    Details = $"Rule '{rule.Name}' execution failed: {ex.Message}"
                }, cancellationToken);

                PublishAutomationEvent(new AutomationEventPayload
                {
                    DeviceId = deviceId,
                    RuleId = rule.Id,
                    RuleName = rule.Name,
                    Success = false,
                    Error = ex.Message
                }, RealtimeEventType.AutomationFailed);

                await TryCreateFailureAlertAsync(deviceId, rule, ex.Message, cancellationToken);
            }

            return executionResult;
        }
        catch (Exception ex)
        {
            executionResult.Error = ex.Message;
            _logger.LogError(ex, "Error evaluating rule {RuleId} ('{RuleName}')", rule.Id, rule.Name);

            await _auditLogService.CreateAsync(new CreateAuditLogRequest
            {
                UserId = 0,
                Action = "AutomationRuleEvaluationError",
                EntityType = "AutomationRule",
                EntityId = rule.Id,
                Details = $"Rule '{rule.Name}' evaluation error: {ex.Message}"
            }, cancellationToken);

            await TryCreateFailureAlertAsync(deviceId, rule, ex.Message, cancellationToken);

            PublishAutomationEvent(new AutomationEventPayload
            {
                DeviceId = deviceId,
                RuleId = rule.Id,
                RuleName = rule.Name,
                Success = false,
                Error = ex.Message
            }, RealtimeEventType.AutomationFailed);

            return executionResult;
        }
    }

    private void PublishAutomationEvent(AutomationEventPayload payload, RealtimeEventType eventType)
    {
        if (_realtimeEvents is null)
            return;

        try
        {
            _realtimeEvents.Publish(new RealtimeEvent
            {
                EventType = eventType,
                DeviceId = payload.DeviceId,
                Payload = payload
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to publish realtime automation event for rule {RuleId}", payload.RuleId);
        }
    }

    private async Task TryCreateFailureAlertAsync(
        int deviceId,
        AutomationRule rule,
        string errorMessage,
        CancellationToken cancellationToken)
    {
        if (_alertEngineService == null)
        {
            return;
        }

        try
        {
            await _alertEngineService.CreateAutomationFailureAlertAsync(
                deviceId,
                rule.Id,
                rule.Name,
                errorMessage,
                cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create automation failure alert for rule {RuleId}", rule.Id);
        }
    }
}

// Simple in-memory cooldown tracker
internal sealed class CooldownTracker
{
    private readonly Dictionary<string, DateTime> _cooldowns = new();
    private readonly object _lock = new();

    public bool IsInCooldown(string key)
    {
        lock (_lock)
        {
            if (_cooldowns.TryGetValue(key, out var expiry))
            {
                if (DateTime.UtcNow < expiry)
                    return true;

                _cooldowns.Remove(key);
            }
            return false;
        }
    }

    public void SetCooldown(string key, TimeSpan duration)
    {
        lock (_lock)
        {
            _cooldowns[key] = DateTime.UtcNow.Add(duration);
        }
    }

    // Periodic cleanup to prevent memory growth
    public void Cleanup()
    {
        lock (_lock)
        {
            var now = DateTime.UtcNow;
            var keysToRemove = _cooldowns
                .Where(kvp => kvp.Value < now)
                .Select(kvp => kvp.Key)
                .ToList();

            foreach (var key in keysToRemove)
            {
                _cooldowns.Remove(key);
            }
        }
    }
}