from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="UpgradeHarbor")

_WIRE_NAMES = camel_names(
    "Id",
    "Name",
    "OsPlatform",
)


@_attrs_define
class UpgradeHarbor:
    """
    Attributes:
        id (str):
        name (str):
        os_platform (None | str | Unset):
    """

    id: str
    name: str
    os_platform: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        name = self.name

        os_platform: None | str | Unset
        if isinstance(self.os_platform, Unset):
            os_platform = UNSET
        else:
            os_platform = self.os_platform

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "Name": name,
            }
        )
        if os_platform is not UNSET:
            field_dict["OsPlatform"] = os_platform

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        name = d.pop("Name")

        def _parse_os_platform(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        os_platform = _parse_os_platform(d.pop("OsPlatform", UNSET))

        upgrade_harbor = cls(
            id=id,
            name=name,
            os_platform=os_platform,
        )

        upgrade_harbor.additional_properties = d
        return upgrade_harbor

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
