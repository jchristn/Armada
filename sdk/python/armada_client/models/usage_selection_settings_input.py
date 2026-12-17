from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.captain_selection_strategy_enum import CaptainSelectionStrategyEnum
from ..models.usage_selection_mode_enum import UsageSelectionModeEnum
from ..models.usage_unknown_behavior_enum import UsageUnknownBehaviorEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="UsageSelectionSettingsInput")

_WIRE_NAMES = camel_names(
    "Strategy",
    "Mode",
    "UnknownUsageBehavior",
    "ReservePercent",
    "ComfortableHeadroomPercent",
    "PerAttemptReservationPercent",
    "MaximumFreshnessSeconds",
    "UnknownRetrySeconds",
    "ProviderCooldownSeconds",
    "SettlementLagSeconds",
    "MaximumUnsettledSeconds",
    "DecisionRetentionDays",
    "MaximumCandidates",
    "ApiKeyWindowHours",
)


@_attrs_define
class UsageSelectionSettingsInput:
    """
    Attributes:
        strategy (CaptainSelectionStrategyEnum | Unset):
        mode (UsageSelectionModeEnum | Unset):
        unknown_usage_behavior (UsageUnknownBehaviorEnum | Unset):
        reserve_percent (float | Unset):
        comfortable_headroom_percent (float | Unset):
        per_attempt_reservation_percent (float | Unset):
        maximum_freshness_seconds (int | Unset):
        unknown_retry_seconds (int | Unset):
        provider_cooldown_seconds (int | Unset):
        settlement_lag_seconds (int | Unset):
        maximum_unsettled_seconds (int | Unset):
        decision_retention_days (int | Unset):
        maximum_candidates (int | Unset):
        api_key_window_hours (int | Unset):
    """

    strategy: CaptainSelectionStrategyEnum | Unset = UNSET
    mode: UsageSelectionModeEnum | Unset = UNSET
    unknown_usage_behavior: UsageUnknownBehaviorEnum | Unset = UNSET
    reserve_percent: float | Unset = UNSET
    comfortable_headroom_percent: float | Unset = UNSET
    per_attempt_reservation_percent: float | Unset = UNSET
    maximum_freshness_seconds: int | Unset = UNSET
    unknown_retry_seconds: int | Unset = UNSET
    provider_cooldown_seconds: int | Unset = UNSET
    settlement_lag_seconds: int | Unset = UNSET
    maximum_unsettled_seconds: int | Unset = UNSET
    decision_retention_days: int | Unset = UNSET
    maximum_candidates: int | Unset = UNSET
    api_key_window_hours: int | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        strategy: str | Unset = UNSET
        if not isinstance(self.strategy, Unset):
            strategy = self.strategy.value

        mode: str | Unset = UNSET
        if not isinstance(self.mode, Unset):
            mode = self.mode.value

        unknown_usage_behavior: str | Unset = UNSET
        if not isinstance(self.unknown_usage_behavior, Unset):
            unknown_usage_behavior = self.unknown_usage_behavior.value

        reserve_percent = self.reserve_percent

        comfortable_headroom_percent = self.comfortable_headroom_percent

        per_attempt_reservation_percent = self.per_attempt_reservation_percent

        maximum_freshness_seconds = self.maximum_freshness_seconds

        unknown_retry_seconds = self.unknown_retry_seconds

        provider_cooldown_seconds = self.provider_cooldown_seconds

        settlement_lag_seconds = self.settlement_lag_seconds

        maximum_unsettled_seconds = self.maximum_unsettled_seconds

        decision_retention_days = self.decision_retention_days

        maximum_candidates = self.maximum_candidates

        api_key_window_hours = self.api_key_window_hours

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if strategy is not UNSET:
            field_dict["Strategy"] = strategy
        if mode is not UNSET:
            field_dict["Mode"] = mode
        if unknown_usage_behavior is not UNSET:
            field_dict["UnknownUsageBehavior"] = unknown_usage_behavior
        if reserve_percent is not UNSET:
            field_dict["ReservePercent"] = reserve_percent
        if comfortable_headroom_percent is not UNSET:
            field_dict["ComfortableHeadroomPercent"] = comfortable_headroom_percent
        if per_attempt_reservation_percent is not UNSET:
            field_dict["PerAttemptReservationPercent"] = per_attempt_reservation_percent
        if maximum_freshness_seconds is not UNSET:
            field_dict["MaximumFreshnessSeconds"] = maximum_freshness_seconds
        if unknown_retry_seconds is not UNSET:
            field_dict["UnknownRetrySeconds"] = unknown_retry_seconds
        if provider_cooldown_seconds is not UNSET:
            field_dict["ProviderCooldownSeconds"] = provider_cooldown_seconds
        if settlement_lag_seconds is not UNSET:
            field_dict["SettlementLagSeconds"] = settlement_lag_seconds
        if maximum_unsettled_seconds is not UNSET:
            field_dict["MaximumUnsettledSeconds"] = maximum_unsettled_seconds
        if decision_retention_days is not UNSET:
            field_dict["DecisionRetentionDays"] = decision_retention_days
        if maximum_candidates is not UNSET:
            field_dict["MaximumCandidates"] = maximum_candidates
        if api_key_window_hours is not UNSET:
            field_dict["ApiKeyWindowHours"] = api_key_window_hours

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        _strategy = d.pop("Strategy", UNSET)
        strategy: CaptainSelectionStrategyEnum | Unset
        if isinstance(_strategy, Unset):
            strategy = UNSET
        else:
            strategy = CaptainSelectionStrategyEnum(_strategy)

        _mode = d.pop("Mode", UNSET)
        mode: UsageSelectionModeEnum | Unset
        if isinstance(_mode, Unset):
            mode = UNSET
        else:
            mode = UsageSelectionModeEnum(_mode)

        _unknown_usage_behavior = d.pop("UnknownUsageBehavior", UNSET)
        unknown_usage_behavior: UsageUnknownBehaviorEnum | Unset
        if isinstance(_unknown_usage_behavior, Unset):
            unknown_usage_behavior = UNSET
        else:
            unknown_usage_behavior = UsageUnknownBehaviorEnum(_unknown_usage_behavior)

        reserve_percent = d.pop("ReservePercent", UNSET)

        comfortable_headroom_percent = d.pop("ComfortableHeadroomPercent", UNSET)

        per_attempt_reservation_percent = d.pop("PerAttemptReservationPercent", UNSET)

        maximum_freshness_seconds = d.pop("MaximumFreshnessSeconds", UNSET)

        unknown_retry_seconds = d.pop("UnknownRetrySeconds", UNSET)

        provider_cooldown_seconds = d.pop("ProviderCooldownSeconds", UNSET)

        settlement_lag_seconds = d.pop("SettlementLagSeconds", UNSET)

        maximum_unsettled_seconds = d.pop("MaximumUnsettledSeconds", UNSET)

        decision_retention_days = d.pop("DecisionRetentionDays", UNSET)

        maximum_candidates = d.pop("MaximumCandidates", UNSET)

        api_key_window_hours = d.pop("ApiKeyWindowHours", UNSET)

        usage_selection_settings_input = cls(
            strategy=strategy,
            mode=mode,
            unknown_usage_behavior=unknown_usage_behavior,
            reserve_percent=reserve_percent,
            comfortable_headroom_percent=comfortable_headroom_percent,
            per_attempt_reservation_percent=per_attempt_reservation_percent,
            maximum_freshness_seconds=maximum_freshness_seconds,
            unknown_retry_seconds=unknown_retry_seconds,
            provider_cooldown_seconds=provider_cooldown_seconds,
            settlement_lag_seconds=settlement_lag_seconds,
            maximum_unsettled_seconds=maximum_unsettled_seconds,
            decision_retention_days=decision_retention_days,
            maximum_candidates=maximum_candidates,
            api_key_window_hours=api_key_window_hours,
        )

        usage_selection_settings_input.additional_properties = d
        return usage_selection_settings_input

    @property
    def additional_keys(self) -> list[str]:
        return list(self.additional_properties.keys())

    def __getitem__(self, key: str) -> Any:
        return self.additional_properties[key]

    def __setitem__(self, key: str, value: Any) -> None:
        self.additional_properties[key] = value

    def __delitem__(self, key: str) -> None:
        del self.additional_properties[key]

    def __contains__(self, key: str) -> bool:
        return key in self.additional_properties
