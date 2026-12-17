from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="ObjectiveRefinementSessionCreateRequest")

_WIRE_NAMES = camel_names(
    "CaptainId",
    "FleetId",
    "VesselId",
    "Title",
    "InitialMessage",
)


@_attrs_define
class ObjectiveRefinementSessionCreateRequest:
    """
    Attributes:
        captain_id (str | Unset):
        fleet_id (None | str | Unset):
        vessel_id (None | str | Unset):
        title (None | str | Unset):
        initial_message (None | str | Unset):
    """

    captain_id: str | Unset = UNSET
    fleet_id: None | str | Unset = UNSET
    vessel_id: None | str | Unset = UNSET
    title: None | str | Unset = UNSET
    initial_message: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        captain_id = self.captain_id

        fleet_id: None | str | Unset
        if isinstance(self.fleet_id, Unset):
            fleet_id = UNSET
        else:
            fleet_id = self.fleet_id

        vessel_id: None | str | Unset
        if isinstance(self.vessel_id, Unset):
            vessel_id = UNSET
        else:
            vessel_id = self.vessel_id

        title: None | str | Unset
        if isinstance(self.title, Unset):
            title = UNSET
        else:
            title = self.title

        initial_message: None | str | Unset
        if isinstance(self.initial_message, Unset):
            initial_message = UNSET
        else:
            initial_message = self.initial_message

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if captain_id is not UNSET:
            field_dict["CaptainId"] = captain_id
        if fleet_id is not UNSET:
            field_dict["FleetId"] = fleet_id
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if title is not UNSET:
            field_dict["Title"] = title
        if initial_message is not UNSET:
            field_dict["InitialMessage"] = initial_message

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        captain_id = d.pop("CaptainId", UNSET)

        def _parse_fleet_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        fleet_id = _parse_fleet_id(d.pop("FleetId", UNSET))

        def _parse_vessel_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_id = _parse_vessel_id(d.pop("VesselId", UNSET))

        def _parse_title(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        title = _parse_title(d.pop("Title", UNSET))

        def _parse_initial_message(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        initial_message = _parse_initial_message(d.pop("InitialMessage", UNSET))

        objective_refinement_session_create_request = cls(
            captain_id=captain_id,
            fleet_id=fleet_id,
            vessel_id=vessel_id,
            title=title,
            initial_message=initial_message,
        )

        objective_refinement_session_create_request.additional_properties = d
        return objective_refinement_session_create_request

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
