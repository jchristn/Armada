from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.captain_selection_strategy_enum import CaptainSelectionStrategyEnum
from ..models.usage_selection_mode_enum import UsageSelectionModeEnum
from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.captain_selection_decision_view import CaptainSelectionDecisionView
    from ..models.usage_selection_recovery import UsageSelectionRecovery


T = TypeVar("T", bound="CaptainSelectionSummary")

_WIRE_NAMES = camel_names(
    "CanManageRecovery",
    "MissionId",
    "CurrentMode",
    "CurrentStrategy",
    "HistoryAvailable",
    "Recovery",
    "CurrentAttempt",
    "LatestDecision",
)


@_attrs_define
class CaptainSelectionSummary:
    """
    Attributes:
        can_manage_recovery (bool):
        mission_id (str):
        current_mode (UsageSelectionModeEnum):
        current_strategy (CaptainSelectionStrategyEnum):
        history_available (bool):
        recovery (None | Unset | UsageSelectionRecovery):
        current_attempt (CaptainSelectionDecisionView | None | Unset):
        latest_decision (CaptainSelectionDecisionView | None | Unset):
    """

    can_manage_recovery: bool
    mission_id: str
    current_mode: UsageSelectionModeEnum
    current_strategy: CaptainSelectionStrategyEnum
    history_available: bool
    recovery: None | Unset | UsageSelectionRecovery = UNSET
    current_attempt: CaptainSelectionDecisionView | None | Unset = UNSET
    latest_decision: CaptainSelectionDecisionView | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.captain_selection_decision_view import CaptainSelectionDecisionView  # noqa: PLC0415
        from ..models.usage_selection_recovery import UsageSelectionRecovery  # noqa: PLC0415

        can_manage_recovery = self.can_manage_recovery

        mission_id = self.mission_id

        current_mode = self.current_mode.value

        current_strategy = self.current_strategy.value

        history_available = self.history_available

        recovery: dict[str, Any] | None | Unset
        if isinstance(self.recovery, Unset):
            recovery = UNSET
        elif isinstance(self.recovery, UsageSelectionRecovery):
            recovery = self.recovery.to_dict()
        else:
            recovery = self.recovery

        current_attempt: dict[str, Any] | None | Unset
        if isinstance(self.current_attempt, Unset):
            current_attempt = UNSET
        elif isinstance(self.current_attempt, CaptainSelectionDecisionView):
            current_attempt = self.current_attempt.to_dict()
        else:
            current_attempt = self.current_attempt

        latest_decision: dict[str, Any] | None | Unset
        if isinstance(self.latest_decision, Unset):
            latest_decision = UNSET
        elif isinstance(self.latest_decision, CaptainSelectionDecisionView):
            latest_decision = self.latest_decision.to_dict()
        else:
            latest_decision = self.latest_decision

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "CanManageRecovery": can_manage_recovery,
                "MissionId": mission_id,
                "CurrentMode": current_mode,
                "CurrentStrategy": current_strategy,
                "HistoryAvailable": history_available,
            }
        )
        if recovery is not UNSET:
            field_dict["Recovery"] = recovery
        if current_attempt is not UNSET:
            field_dict["CurrentAttempt"] = current_attempt
        if latest_decision is not UNSET:
            field_dict["LatestDecision"] = latest_decision

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.captain_selection_decision_view import CaptainSelectionDecisionView  # noqa: PLC0415
        from ..models.usage_selection_recovery import UsageSelectionRecovery  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        can_manage_recovery = d.pop("CanManageRecovery")

        mission_id = d.pop("MissionId")

        current_mode = UsageSelectionModeEnum(d.pop("CurrentMode"))

        current_strategy = CaptainSelectionStrategyEnum(d.pop("CurrentStrategy"))

        history_available = d.pop("HistoryAvailable")

        def _parse_recovery(data: object) -> None | Unset | UsageSelectionRecovery:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                recovery_type_0 = UsageSelectionRecovery.from_dict(data)

                return recovery_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | Unset | UsageSelectionRecovery, data)

        recovery = _parse_recovery(d.pop("Recovery", UNSET))

        def _parse_current_attempt(data: object) -> CaptainSelectionDecisionView | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                current_attempt_type_0 = CaptainSelectionDecisionView.from_dict(data)

                return current_attempt_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(CaptainSelectionDecisionView | None | Unset, data)

        current_attempt = _parse_current_attempt(d.pop("CurrentAttempt", UNSET))

        def _parse_latest_decision(data: object) -> CaptainSelectionDecisionView | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                latest_decision_type_0 = CaptainSelectionDecisionView.from_dict(data)

                return latest_decision_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(CaptainSelectionDecisionView | None | Unset, data)

        latest_decision = _parse_latest_decision(d.pop("LatestDecision", UNSET))

        captain_selection_summary = cls(
            can_manage_recovery=can_manage_recovery,
            mission_id=mission_id,
            current_mode=current_mode,
            current_strategy=current_strategy,
            history_available=history_available,
            recovery=recovery,
            current_attempt=current_attempt,
            latest_decision=latest_decision,
        )

        captain_selection_summary.additional_properties = d
        return captain_selection_summary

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
