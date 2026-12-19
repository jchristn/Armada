from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.mission_assignment_blocker_reason_enum import MissionAssignmentBlockerReasonEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.assignment_blocker_advice_input import AssignmentBlockerAdviceInput
    from ..models.mission_assignment_blocker_input_summary_params_type_0 import (
        MissionAssignmentBlockerInputSummaryParamsType0,
    )
    from ..models.mission_assignment_captain_status_input import MissionAssignmentCaptainStatusInput


T = TypeVar("T", bound="MissionAssignmentBlockerInput")

_WIRE_NAMES = camel_names(
    "SelectionReasonCode",
    "Reason",
    "Summary",
    "SummaryKey",
    "SummaryParams",
    "Advice",
    "UntilUtc",
    "SelectionNextReconsiderUtc",
    "DependsOnMissionId",
    "BlockingMissionIds",
    "BlockingMissionCount",
    "WaitingAheadCount",
    "Captains",
    "CaptainCount",
    "ComputedUtc",
)


@_attrs_define
class MissionAssignmentBlockerInput:
    """
    Attributes:
        selection_reason_code (None | str | Unset):
        reason (MissionAssignmentBlockerReasonEnum | Unset):
        summary (str | Unset):
        summary_key (None | str | Unset):
        summary_params (MissionAssignmentBlockerInputSummaryParamsType0 | None | Unset):
        advice (list[AssignmentBlockerAdviceInput] | Unset):
        until_utc (datetime.datetime | None | Unset):
        selection_next_reconsider_utc (datetime.datetime | None | Unset):
        depends_on_mission_id (None | str | Unset):
        blocking_mission_ids (list[str] | Unset):
        blocking_mission_count (int | Unset):
        waiting_ahead_count (int | None | Unset):
        captains (list[MissionAssignmentCaptainStatusInput] | Unset):
        captain_count (int | Unset):
        computed_utc (datetime.datetime | Unset):
    """

    selection_reason_code: None | str | Unset = UNSET
    reason: MissionAssignmentBlockerReasonEnum | Unset = UNSET
    summary: str | Unset = UNSET
    summary_key: None | str | Unset = UNSET
    summary_params: MissionAssignmentBlockerInputSummaryParamsType0 | None | Unset = UNSET
    advice: list[AssignmentBlockerAdviceInput] | Unset = UNSET
    until_utc: datetime.datetime | None | Unset = UNSET
    selection_next_reconsider_utc: datetime.datetime | None | Unset = UNSET
    depends_on_mission_id: None | str | Unset = UNSET
    blocking_mission_ids: list[str] | Unset = UNSET
    blocking_mission_count: int | Unset = UNSET
    waiting_ahead_count: int | None | Unset = UNSET
    captains: list[MissionAssignmentCaptainStatusInput] | Unset = UNSET
    captain_count: int | Unset = UNSET
    computed_utc: datetime.datetime | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.mission_assignment_blocker_input_summary_params_type_0 import (
            MissionAssignmentBlockerInputSummaryParamsType0,  # noqa: PLC0415
        )

        selection_reason_code: None | str | Unset
        if isinstance(self.selection_reason_code, Unset):
            selection_reason_code = UNSET
        else:
            selection_reason_code = self.selection_reason_code

        reason: str | Unset = UNSET
        if not isinstance(self.reason, Unset):
            reason = self.reason.value

        summary = self.summary

        summary_key: None | str | Unset
        if isinstance(self.summary_key, Unset):
            summary_key = UNSET
        else:
            summary_key = self.summary_key

        summary_params: dict[str, Any] | None | Unset
        if isinstance(self.summary_params, Unset):
            summary_params = UNSET
        elif isinstance(self.summary_params, MissionAssignmentBlockerInputSummaryParamsType0):
            summary_params = self.summary_params.to_dict()
        else:
            summary_params = self.summary_params

        advice: list[dict[str, Any]] | Unset = UNSET
        if not isinstance(self.advice, Unset):
            advice = []
            for advice_item_data in self.advice:
                advice_item = advice_item_data.to_dict()
                advice.append(advice_item)

        until_utc: None | str | Unset
        if isinstance(self.until_utc, Unset):
            until_utc = UNSET
        elif isinstance(self.until_utc, datetime.datetime):
            until_utc = utc_text(self.until_utc)
        else:
            until_utc = self.until_utc

        selection_next_reconsider_utc: None | str | Unset
        if isinstance(self.selection_next_reconsider_utc, Unset):
            selection_next_reconsider_utc = UNSET
        elif isinstance(self.selection_next_reconsider_utc, datetime.datetime):
            selection_next_reconsider_utc = utc_text(self.selection_next_reconsider_utc)
        else:
            selection_next_reconsider_utc = self.selection_next_reconsider_utc

        depends_on_mission_id: None | str | Unset
        if isinstance(self.depends_on_mission_id, Unset):
            depends_on_mission_id = UNSET
        else:
            depends_on_mission_id = self.depends_on_mission_id

        blocking_mission_ids: list[str] | Unset = UNSET
        if not isinstance(self.blocking_mission_ids, Unset):
            blocking_mission_ids = self.blocking_mission_ids

        blocking_mission_count = self.blocking_mission_count

        waiting_ahead_count: int | None | Unset
        if isinstance(self.waiting_ahead_count, Unset):
            waiting_ahead_count = UNSET
        else:
            waiting_ahead_count = self.waiting_ahead_count

        captains: list[dict[str, Any]] | Unset = UNSET
        if not isinstance(self.captains, Unset):
            captains = []
            for captains_item_data in self.captains:
                captains_item = captains_item_data.to_dict()
                captains.append(captains_item)

        captain_count = self.captain_count

        computed_utc: str | Unset = UNSET
        if not isinstance(self.computed_utc, Unset):
            computed_utc = utc_text(self.computed_utc)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if selection_reason_code is not UNSET:
            field_dict["SelectionReasonCode"] = selection_reason_code
        if reason is not UNSET:
            field_dict["Reason"] = reason
        if summary is not UNSET:
            field_dict["Summary"] = summary
        if summary_key is not UNSET:
            field_dict["SummaryKey"] = summary_key
        if summary_params is not UNSET:
            field_dict["SummaryParams"] = summary_params
        if advice is not UNSET:
            field_dict["Advice"] = advice
        if until_utc is not UNSET:
            field_dict["UntilUtc"] = until_utc
        if selection_next_reconsider_utc is not UNSET:
            field_dict["SelectionNextReconsiderUtc"] = selection_next_reconsider_utc
        if depends_on_mission_id is not UNSET:
            field_dict["DependsOnMissionId"] = depends_on_mission_id
        if blocking_mission_ids is not UNSET:
            field_dict["BlockingMissionIds"] = blocking_mission_ids
        if blocking_mission_count is not UNSET:
            field_dict["BlockingMissionCount"] = blocking_mission_count
        if waiting_ahead_count is not UNSET:
            field_dict["WaitingAheadCount"] = waiting_ahead_count
        if captains is not UNSET:
            field_dict["Captains"] = captains
        if captain_count is not UNSET:
            field_dict["CaptainCount"] = captain_count
        if computed_utc is not UNSET:
            field_dict["ComputedUtc"] = computed_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.assignment_blocker_advice_input import AssignmentBlockerAdviceInput  # noqa: PLC0415
        from ..models.mission_assignment_blocker_input_summary_params_type_0 import (
            MissionAssignmentBlockerInputSummaryParamsType0,  # noqa: PLC0415
        )
        from ..models.mission_assignment_captain_status_input import MissionAssignmentCaptainStatusInput  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_selection_reason_code(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        selection_reason_code = _parse_selection_reason_code(d.pop("SelectionReasonCode", UNSET))

        _reason = d.pop("Reason", UNSET)
        reason: MissionAssignmentBlockerReasonEnum | Unset
        if isinstance(_reason, Unset):
            reason = UNSET
        else:
            reason = MissionAssignmentBlockerReasonEnum(_reason)

        summary = d.pop("Summary", UNSET)

        def _parse_summary_key(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        summary_key = _parse_summary_key(d.pop("SummaryKey", UNSET))

        def _parse_summary_params(data: object) -> MissionAssignmentBlockerInputSummaryParamsType0 | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                summary_params_type_0 = MissionAssignmentBlockerInputSummaryParamsType0.from_dict(data)

                return summary_params_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(MissionAssignmentBlockerInputSummaryParamsType0 | None | Unset, data)

        summary_params = _parse_summary_params(d.pop("SummaryParams", UNSET))

        _advice = d.pop("Advice", UNSET)
        advice: list[AssignmentBlockerAdviceInput] | Unset = UNSET
        if _advice is not UNSET:
            advice = []
            for advice_item_data in _advice:
                advice_item = AssignmentBlockerAdviceInput.from_dict(advice_item_data)

                advice.append(advice_item)

        def _parse_until_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                until_utc_type_0 = datetime.datetime.fromisoformat(data)

                return until_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        until_utc = _parse_until_utc(d.pop("UntilUtc", UNSET))

        def _parse_selection_next_reconsider_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                selection_next_reconsider_utc_type_0 = datetime.datetime.fromisoformat(data)

                return selection_next_reconsider_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        selection_next_reconsider_utc = _parse_selection_next_reconsider_utc(d.pop("SelectionNextReconsiderUtc", UNSET))

        def _parse_depends_on_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        depends_on_mission_id = _parse_depends_on_mission_id(d.pop("DependsOnMissionId", UNSET))

        blocking_mission_ids = cast(list[str], d.pop("BlockingMissionIds", UNSET))

        blocking_mission_count = d.pop("BlockingMissionCount", UNSET)

        def _parse_waiting_ahead_count(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        waiting_ahead_count = _parse_waiting_ahead_count(d.pop("WaitingAheadCount", UNSET))

        _captains = d.pop("Captains", UNSET)
        captains: list[MissionAssignmentCaptainStatusInput] | Unset = UNSET
        if _captains is not UNSET:
            captains = []
            for captains_item_data in _captains:
                captains_item = MissionAssignmentCaptainStatusInput.from_dict(captains_item_data)

                captains.append(captains_item)

        captain_count = d.pop("CaptainCount", UNSET)

        _computed_utc = d.pop("ComputedUtc", UNSET)
        computed_utc: datetime.datetime | Unset
        if isinstance(_computed_utc, Unset):
            computed_utc = UNSET
        else:
            computed_utc = datetime.datetime.fromisoformat(_computed_utc)

        mission_assignment_blocker_input = cls(
            selection_reason_code=selection_reason_code,
            reason=reason,
            summary=summary,
            summary_key=summary_key,
            summary_params=summary_params,
            advice=advice,
            until_utc=until_utc,
            selection_next_reconsider_utc=selection_next_reconsider_utc,
            depends_on_mission_id=depends_on_mission_id,
            blocking_mission_ids=blocking_mission_ids,
            blocking_mission_count=blocking_mission_count,
            waiting_ahead_count=waiting_ahead_count,
            captains=captains,
            captain_count=captain_count,
            computed_utc=computed_utc,
        )

        mission_assignment_blocker_input.additional_properties = d
        return mission_assignment_blocker_input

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
