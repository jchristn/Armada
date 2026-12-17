from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="FleetRecommendationApplyFleet")

_WIRE_NAMES = camel_names(
    "Name",
    "Description",
    "VesselIds",
)


@_attrs_define
class FleetRecommendationApplyFleet:
    """
    Attributes:
        name (str | Unset):
        description (None | str | Unset):
        vessel_ids (list[str] | Unset):
    """

    name: str | Unset = UNSET
    description: None | str | Unset = UNSET
    vessel_ids: list[str] | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        name = self.name

        description: None | str | Unset
        if isinstance(self.description, Unset):
            description = UNSET
        else:
            description = self.description

        vessel_ids: list[str] | Unset = UNSET
        if not isinstance(self.vessel_ids, Unset):
            vessel_ids = self.vessel_ids

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if name is not UNSET:
            field_dict["Name"] = name
        if description is not UNSET:
            field_dict["Description"] = description
        if vessel_ids is not UNSET:
            field_dict["VesselIds"] = vessel_ids

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        name = d.pop("Name", UNSET)

        def _parse_description(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        description = _parse_description(d.pop("Description", UNSET))

        vessel_ids = cast(list[str], d.pop("VesselIds", UNSET))

        fleet_recommendation_apply_fleet = cls(
            name=name,
            description=description,
            vessel_ids=vessel_ids,
        )

        fleet_recommendation_apply_fleet.additional_properties = d
        return fleet_recommendation_apply_fleet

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
