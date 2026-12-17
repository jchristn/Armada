from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.fleet_recommendation_apply_fleet import FleetRecommendationApplyFleet


T = TypeVar("T", bound="FleetRecommendationApplyRequest")

_WIRE_NAMES = camel_names(
    "Fleets",
)


@_attrs_define
class FleetRecommendationApplyRequest:
    """
    Attributes:
        fleets (list[FleetRecommendationApplyFleet] | Unset):
    """

    fleets: list[FleetRecommendationApplyFleet] | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        fleets: list[dict[str, Any]] | Unset = UNSET
        if not isinstance(self.fleets, Unset):
            fleets = []
            for fleets_item_data in self.fleets:
                fleets_item = fleets_item_data.to_dict()
                fleets.append(fleets_item)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if fleets is not UNSET:
            field_dict["Fleets"] = fleets

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.fleet_recommendation_apply_fleet import FleetRecommendationApplyFleet  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        _fleets = d.pop("Fleets", UNSET)
        fleets: list[FleetRecommendationApplyFleet] | Unset = UNSET
        if _fleets is not UNSET:
            fleets = []
            for fleets_item_data in _fleets:
                fleets_item = FleetRecommendationApplyFleet.from_dict(fleets_item_data)

                fleets.append(fleets_item)

        fleet_recommendation_apply_request = cls(
            fleets=fleets,
        )

        fleet_recommendation_apply_request.additional_properties = d
        return fleet_recommendation_apply_request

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
