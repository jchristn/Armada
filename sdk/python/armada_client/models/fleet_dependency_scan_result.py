from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="FleetDependencyScanResult")

_WIRE_NAMES = camel_names(
    "Scanned",
    "Packages",
    "Dependencies",
    "Unread",
    "FleetId",
)


@_attrs_define
class FleetDependencyScanResult:
    """
    Attributes:
        scanned (int):
        packages (int):
        dependencies (int):
        unread (list[str]):
        fleet_id (None | str | Unset):
    """

    scanned: int
    packages: int
    dependencies: int
    unread: list[str]
    fleet_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        scanned = self.scanned

        packages = self.packages

        dependencies = self.dependencies

        unread = self.unread

        fleet_id: None | str | Unset
        if isinstance(self.fleet_id, Unset):
            fleet_id = UNSET
        else:
            fleet_id = self.fleet_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Scanned": scanned,
                "Packages": packages,
                "Dependencies": dependencies,
                "Unread": unread,
            }
        )
        if fleet_id is not UNSET:
            field_dict["FleetId"] = fleet_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        scanned = d.pop("Scanned")

        packages = d.pop("Packages")

        dependencies = d.pop("Dependencies")

        unread = cast(list[str], d.pop("Unread"))

        def _parse_fleet_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        fleet_id = _parse_fleet_id(d.pop("FleetId", UNSET))

        fleet_dependency_scan_result = cls(
            scanned=scanned,
            packages=packages,
            dependencies=dependencies,
            unread=unread,
            fleet_id=fleet_id,
        )

        fleet_dependency_scan_result.additional_properties = d
        return fleet_dependency_scan_result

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
