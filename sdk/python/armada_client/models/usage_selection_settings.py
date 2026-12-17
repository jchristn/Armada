from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.captain_selection_strategy_enum import CaptainSelectionStrategyEnum
from ..models.usage_selection_mode_enum import UsageSelectionModeEnum
from ..models.usage_unknown_behavior_enum import UsageUnknownBehaviorEnum
from ..wire import camel_names

T = TypeVar("T", bound="UsageSelectionSettings")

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
class UsageSelectionSettings:
    """
    Attributes:
        strategy (CaptainSelectionStrategyEnum):
        mode (UsageSelectionModeEnum):
        unknown_usage_behavior (UsageUnknownBehaviorEnum):
        reserve_percent (float):
        comfortable_headroom_percent (float):
        per_attempt_reservation_percent (float):
        maximum_freshness_seconds (int):
        unknown_retry_seconds (int):
        provider_cooldown_seconds (int):
        settlement_lag_seconds (int):
        maximum_unsettled_seconds (int):
        decision_retention_days (int):
        maximum_candidates (int):
        api_key_window_hours (int):
    """

    strategy: CaptainSelectionStrategyEnum
    mode: UsageSelectionModeEnum
    unknown_usage_behavior: UsageUnknownBehaviorEnum
    reserve_percent: float
    comfortable_headroom_percent: float
    per_attempt_reservation_percent: float
    maximum_freshness_seconds: int
    unknown_retry_seconds: int
    provider_cooldown_seconds: int
    settlement_lag_seconds: int
    maximum_unsettled_seconds: int
    decision_retention_days: int
    maximum_candidates: int
    api_key_window_hours: int
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        strategy = self.strategy.value

        mode = self.mode.value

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
        field_dict.update(
            {
                "Strategy": strategy,
                "Mode": mode,
                "UnknownUsageBehavior": unknown_usage_behavior,
                "ReservePercent": reserve_percent,
                "ComfortableHeadroomPercent": comfortable_headroom_percent,
                "PerAttemptReservationPercent": per_attempt_reservation_percent,
                "MaximumFreshnessSeconds": maximum_freshness_seconds,
                "UnknownRetrySeconds": unknown_retry_seconds,
                "ProviderCooldownSeconds": provider_cooldown_seconds,
                "SettlementLagSeconds": settlement_lag_seconds,
                "MaximumUnsettledSeconds": maximum_unsettled_seconds,
                "DecisionRetentionDays": decision_retention_days,
                "MaximumCandidates": maximum_candidates,
                "ApiKeyWindowHours": api_key_window_hours,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        strategy = CaptainSelectionStrategyEnum(d.pop("Strategy"))

        mode = UsageSelectionModeEnum(d.pop("Mode"))

        unknown_usage_behavior = UsageUnknownBehaviorEnum(d.pop("UnknownUsageBehavior"))

        reserve_percent = d.pop("ReservePercent")

        comfortable_headroom_percent = d.pop("ComfortableHeadroomPercent")

        per_attempt_reservation_percent = d.pop("PerAttemptReservationPercent")

        maximum_freshness_seconds = d.pop("MaximumFreshnessSeconds")

        unknown_retry_seconds = d.pop("UnknownRetrySeconds")

        provider_cooldown_seconds = d.pop("ProviderCooldownSeconds")

        settlement_lag_seconds = d.pop("SettlementLagSeconds")

        maximum_unsettled_seconds = d.pop("MaximumUnsettledSeconds")

        decision_retention_days = d.pop("DecisionRetentionDays")

        maximum_candidates = d.pop("MaximumCandidates")

        api_key_window_hours = d.pop("ApiKeyWindowHours")

        usage_selection_settings = cls(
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

        usage_selection_settings.additional_properties = d
        return usage_selection_settings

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
