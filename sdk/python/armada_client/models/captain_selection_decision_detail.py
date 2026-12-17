from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.captain_selection_decision_view import CaptainSelectionDecisionView
    from ..models.captain_selection_omitted_reason import CaptainSelectionOmittedReason
    from ..models.enumeration_result_of_captain_selection_candidate_view import (
        EnumerationResultOfCaptainSelectionCandidateView,
    )
    from ..models.enumeration_result_of_captain_selection_execution_event import (
        EnumerationResultOfCaptainSelectionExecutionEvent,
    )
    from ..models.usage_selection_recovery import UsageSelectionRecovery
    from ..models.usage_selection_settings import UsageSelectionSettings


T = TypeVar("T", bound="CaptainSelectionDecisionDetail")

_WIRE_NAMES = camel_names(
    "Decision",
    "Policy",
    "Candidates",
    "OmittedCandidates",
    "ExecutionEvents",
    "Recovery",
)


@_attrs_define
class CaptainSelectionDecisionDetail:
    """
    Attributes:
        decision (CaptainSelectionDecisionView):
        policy (UsageSelectionSettings):
        candidates (EnumerationResultOfCaptainSelectionCandidateView):
        omitted_candidates (list[CaptainSelectionOmittedReason]):
        execution_events (EnumerationResultOfCaptainSelectionExecutionEvent):
        recovery (None | Unset | UsageSelectionRecovery):
    """

    decision: CaptainSelectionDecisionView
    policy: UsageSelectionSettings
    candidates: EnumerationResultOfCaptainSelectionCandidateView
    omitted_candidates: list[CaptainSelectionOmittedReason]
    execution_events: EnumerationResultOfCaptainSelectionExecutionEvent
    recovery: None | Unset | UsageSelectionRecovery = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.usage_selection_recovery import UsageSelectionRecovery  # noqa: PLC0415

        decision = self.decision.to_dict()

        policy = self.policy.to_dict()

        candidates = self.candidates.to_dict()

        omitted_candidates = []
        for omitted_candidates_item_data in self.omitted_candidates:
            omitted_candidates_item = omitted_candidates_item_data.to_dict()
            omitted_candidates.append(omitted_candidates_item)

        execution_events = self.execution_events.to_dict()

        recovery: dict[str, Any] | None | Unset
        if isinstance(self.recovery, Unset):
            recovery = UNSET
        elif isinstance(self.recovery, UsageSelectionRecovery):
            recovery = self.recovery.to_dict()
        else:
            recovery = self.recovery

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Decision": decision,
                "Policy": policy,
                "Candidates": candidates,
                "OmittedCandidates": omitted_candidates,
                "ExecutionEvents": execution_events,
            }
        )
        if recovery is not UNSET:
            field_dict["Recovery"] = recovery

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.captain_selection_decision_view import CaptainSelectionDecisionView  # noqa: PLC0415
        from ..models.captain_selection_omitted_reason import CaptainSelectionOmittedReason  # noqa: PLC0415
        from ..models.enumeration_result_of_captain_selection_candidate_view import (
            EnumerationResultOfCaptainSelectionCandidateView,  # noqa: PLC0415
        )
        from ..models.enumeration_result_of_captain_selection_execution_event import (
            EnumerationResultOfCaptainSelectionExecutionEvent,  # noqa: PLC0415
        )
        from ..models.usage_selection_recovery import UsageSelectionRecovery  # noqa: PLC0415
        from ..models.usage_selection_settings import UsageSelectionSettings  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        decision = CaptainSelectionDecisionView.from_dict(d.pop("Decision"))

        policy = UsageSelectionSettings.from_dict(d.pop("Policy"))

        candidates = EnumerationResultOfCaptainSelectionCandidateView.from_dict(d.pop("Candidates"))

        omitted_candidates = []
        _omitted_candidates = d.pop("OmittedCandidates")
        for omitted_candidates_item_data in _omitted_candidates:
            omitted_candidates_item = CaptainSelectionOmittedReason.from_dict(omitted_candidates_item_data)

            omitted_candidates.append(omitted_candidates_item)

        execution_events = EnumerationResultOfCaptainSelectionExecutionEvent.from_dict(d.pop("ExecutionEvents"))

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

        captain_selection_decision_detail = cls(
            decision=decision,
            policy=policy,
            candidates=candidates,
            omitted_candidates=omitted_candidates,
            execution_events=execution_events,
            recovery=recovery,
        )

        captain_selection_decision_detail.additional_properties = d
        return captain_selection_decision_detail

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
