from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.fleet import Fleet


T = TypeVar("T", bound="FleetDetailResponse")

_WIRE_NAMES = camel_names(
    "VesselCount",
    "Fleet",
)


@_attrs_define
class FleetDetailResponse:
    """
    Attributes:
        vessel_count (int):
        fleet (Fleet | None | Unset):
    """

    vessel_count: int
    fleet: Fleet | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.fleet import Fleet  # noqa: PLC0415

        vessel_count = self.vessel_count

        fleet: dict[str, Any] | None | Unset
        if isinstance(self.fleet, Unset):
            fleet = UNSET
        elif isinstance(self.fleet, Fleet):
            fleet = self.fleet.to_dict()
        else:
            fleet = self.fleet

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "VesselCount": vessel_count,
            }
        )
        if fleet is not UNSET:
            field_dict["Fleet"] = fleet

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.fleet import Fleet  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        vessel_count = d.pop("VesselCount")

        def _parse_fleet(data: object) -> Fleet | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                fleet_type_0 = Fleet.from_dict(data)

                return fleet_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(Fleet | None | Unset, data)

        fleet = _parse_fleet(d.pop("Fleet", UNSET))

        fleet_detail_response = cls(
            vessel_count=vessel_count,
            fleet=fleet,
        )

        fleet_detail_response.additional_properties = d
        return fleet_detail_response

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
