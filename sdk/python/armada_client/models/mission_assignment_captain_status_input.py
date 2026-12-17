from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.captain_state_enum import CaptainStateEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="MissionAssignmentCaptainStatusInput")

_WIRE_NAMES = camel_names(
    "CaptainId",
    "CaptainName",
    "State",
    "Detail",
    "MissionId",
    "PlanningSessionId",
    "RefinementSessionId",
    "ObjectiveId",
    "QuarantineUntilUtc",
    "QuarantineReason",
    "EligibleForMission",
)


@_attrs_define
class MissionAssignmentCaptainStatusInput:
    """
    Attributes:
        captain_id (str | Unset):
        captain_name (None | str | Unset):
        state (CaptainStateEnum | Unset):
        detail (str | Unset):
        mission_id (None | str | Unset):
        planning_session_id (None | str | Unset):
        refinement_session_id (None | str | Unset):
        objective_id (None | str | Unset):
        quarantine_until_utc (datetime.datetime | None | Unset):
        quarantine_reason (None | str | Unset):
        eligible_for_mission (bool | None | Unset):
    """

    captain_id: str | Unset = UNSET
    captain_name: None | str | Unset = UNSET
    state: CaptainStateEnum | Unset = UNSET
    detail: str | Unset = UNSET
    mission_id: None | str | Unset = UNSET
    planning_session_id: None | str | Unset = UNSET
    refinement_session_id: None | str | Unset = UNSET
    objective_id: None | str | Unset = UNSET
    quarantine_until_utc: datetime.datetime | None | Unset = UNSET
    quarantine_reason: None | str | Unset = UNSET
    eligible_for_mission: bool | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        captain_id = self.captain_id

        captain_name: None | str | Unset
        if isinstance(self.captain_name, Unset):
            captain_name = UNSET
        else:
            captain_name = self.captain_name

        state: str | Unset = UNSET
        if not isinstance(self.state, Unset):
            state = self.state.value

        detail = self.detail

        mission_id: None | str | Unset
        if isinstance(self.mission_id, Unset):
            mission_id = UNSET
        else:
            mission_id = self.mission_id

        planning_session_id: None | str | Unset
        if isinstance(self.planning_session_id, Unset):
            planning_session_id = UNSET
        else:
            planning_session_id = self.planning_session_id

        refinement_session_id: None | str | Unset
        if isinstance(self.refinement_session_id, Unset):
            refinement_session_id = UNSET
        else:
            refinement_session_id = self.refinement_session_id

        objective_id: None | str | Unset
        if isinstance(self.objective_id, Unset):
            objective_id = UNSET
        else:
            objective_id = self.objective_id

        quarantine_until_utc: None | str | Unset
        if isinstance(self.quarantine_until_utc, Unset):
            quarantine_until_utc = UNSET
        elif isinstance(self.quarantine_until_utc, datetime.datetime):
            quarantine_until_utc = utc_text(self.quarantine_until_utc)
        else:
            quarantine_until_utc = self.quarantine_until_utc

        quarantine_reason: None | str | Unset
        if isinstance(self.quarantine_reason, Unset):
            quarantine_reason = UNSET
        else:
            quarantine_reason = self.quarantine_reason

        eligible_for_mission: bool | None | Unset
        if isinstance(self.eligible_for_mission, Unset):
            eligible_for_mission = UNSET
        else:
            eligible_for_mission = self.eligible_for_mission

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if captain_id is not UNSET:
            field_dict["CaptainId"] = captain_id
        if captain_name is not UNSET:
            field_dict["CaptainName"] = captain_name
        if state is not UNSET:
            field_dict["State"] = state
        if detail is not UNSET:
            field_dict["Detail"] = detail
        if mission_id is not UNSET:
            field_dict["MissionId"] = mission_id
        if planning_session_id is not UNSET:
            field_dict["PlanningSessionId"] = planning_session_id
        if refinement_session_id is not UNSET:
            field_dict["RefinementSessionId"] = refinement_session_id
        if objective_id is not UNSET:
            field_dict["ObjectiveId"] = objective_id
        if quarantine_until_utc is not UNSET:
            field_dict["QuarantineUntilUtc"] = quarantine_until_utc
        if quarantine_reason is not UNSET:
            field_dict["QuarantineReason"] = quarantine_reason
        if eligible_for_mission is not UNSET:
            field_dict["EligibleForMission"] = eligible_for_mission

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        captain_id = d.pop("CaptainId", UNSET)

        def _parse_captain_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        captain_name = _parse_captain_name(d.pop("CaptainName", UNSET))

        _state = d.pop("State", UNSET)
        state: CaptainStateEnum | Unset
        if isinstance(_state, Unset):
            state = UNSET
        else:
            state = CaptainStateEnum(_state)

        detail = d.pop("Detail", UNSET)

        def _parse_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        mission_id = _parse_mission_id(d.pop("MissionId", UNSET))

        def _parse_planning_session_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        planning_session_id = _parse_planning_session_id(d.pop("PlanningSessionId", UNSET))

        def _parse_refinement_session_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        refinement_session_id = _parse_refinement_session_id(d.pop("RefinementSessionId", UNSET))

        def _parse_objective_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        objective_id = _parse_objective_id(d.pop("ObjectiveId", UNSET))

        def _parse_quarantine_until_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                quarantine_until_utc_type_0 = datetime.datetime.fromisoformat(data)

                return quarantine_until_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        quarantine_until_utc = _parse_quarantine_until_utc(d.pop("QuarantineUntilUtc", UNSET))

        def _parse_quarantine_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        quarantine_reason = _parse_quarantine_reason(d.pop("QuarantineReason", UNSET))

        def _parse_eligible_for_mission(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        eligible_for_mission = _parse_eligible_for_mission(d.pop("EligibleForMission", UNSET))

        mission_assignment_captain_status_input = cls(
            captain_id=captain_id,
            captain_name=captain_name,
            state=state,
            detail=detail,
            mission_id=mission_id,
            planning_session_id=planning_session_id,
            refinement_session_id=refinement_session_id,
            objective_id=objective_id,
            quarantine_until_utc=quarantine_until_utc,
            quarantine_reason=quarantine_reason,
            eligible_for_mission=eligible_for_mission,
        )

        mission_assignment_captain_status_input.additional_properties = d
        return mission_assignment_captain_status_input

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
