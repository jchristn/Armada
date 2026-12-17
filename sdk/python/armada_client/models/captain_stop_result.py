from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="CaptainStopResult")

_WIRE_NAMES = camel_names(
    "Status",
    "PlanningSessionId",
    "ObjectiveRefinementSessionId",
)


@_attrs_define
class CaptainStopResult:
    """
    Attributes:
        status (str):
        planning_session_id (None | str | Unset):
        objective_refinement_session_id (None | str | Unset):
    """

    status: str
    planning_session_id: None | str | Unset = UNSET
    objective_refinement_session_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        status = self.status

        planning_session_id: None | str | Unset
        if isinstance(self.planning_session_id, Unset):
            planning_session_id = UNSET
        else:
            planning_session_id = self.planning_session_id

        objective_refinement_session_id: None | str | Unset
        if isinstance(self.objective_refinement_session_id, Unset):
            objective_refinement_session_id = UNSET
        else:
            objective_refinement_session_id = self.objective_refinement_session_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Status": status,
            }
        )
        if planning_session_id is not UNSET:
            field_dict["PlanningSessionId"] = planning_session_id
        if objective_refinement_session_id is not UNSET:
            field_dict["ObjectiveRefinementSessionId"] = objective_refinement_session_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        status = d.pop("Status")

        def _parse_planning_session_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        planning_session_id = _parse_planning_session_id(d.pop("PlanningSessionId", UNSET))

        def _parse_objective_refinement_session_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        objective_refinement_session_id = _parse_objective_refinement_session_id(
            d.pop("ObjectiveRefinementSessionId", UNSET)
        )

        captain_stop_result = cls(
            status=status,
            planning_session_id=planning_session_id,
            objective_refinement_session_id=objective_refinement_session_id,
        )

        captain_stop_result.additional_properties = d
        return captain_stop_result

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
