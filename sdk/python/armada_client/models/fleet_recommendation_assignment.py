from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="FleetRecommendationAssignment")

_WIRE_NAMES = camel_names(
    "VesselId",
    "FleetId",
    "FleetName",
    "VesselName",
    "PreviousFleetId",
)


@_attrs_define
class FleetRecommendationAssignment:
    """
    Attributes:
        vessel_id (str):
        fleet_id (str):
        fleet_name (str):
        vessel_name (None | str | Unset):
        previous_fleet_id (None | str | Unset):
    """

    vessel_id: str
    fleet_id: str
    fleet_name: str
    vessel_name: None | str | Unset = UNSET
    previous_fleet_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        vessel_id = self.vessel_id

        fleet_id = self.fleet_id

        fleet_name = self.fleet_name

        vessel_name: None | str | Unset
        if isinstance(self.vessel_name, Unset):
            vessel_name = UNSET
        else:
            vessel_name = self.vessel_name

        previous_fleet_id: None | str | Unset
        if isinstance(self.previous_fleet_id, Unset):
            previous_fleet_id = UNSET
        else:
            previous_fleet_id = self.previous_fleet_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "VesselId": vessel_id,
                "FleetId": fleet_id,
                "FleetName": fleet_name,
            }
        )
        if vessel_name is not UNSET:
            field_dict["VesselName"] = vessel_name
        if previous_fleet_id is not UNSET:
            field_dict["PreviousFleetId"] = previous_fleet_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        vessel_id = d.pop("VesselId")

        fleet_id = d.pop("FleetId")

        fleet_name = d.pop("FleetName")

        def _parse_vessel_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_name = _parse_vessel_name(d.pop("VesselName", UNSET))

        def _parse_previous_fleet_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        previous_fleet_id = _parse_previous_fleet_id(d.pop("PreviousFleetId", UNSET))

        fleet_recommendation_assignment = cls(
            vessel_id=vessel_id,
            fleet_id=fleet_id,
            fleet_name=fleet_name,
            vessel_name=vessel_name,
            previous_fleet_id=previous_fleet_id,
        )

        fleet_recommendation_assignment.additional_properties = d
        return fleet_recommendation_assignment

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
