from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="BatteryPackEditRequest")

_WIRE_NAMES = camel_names(
    "PackId",
    "ManifestJson",
)


@_attrs_define
class BatteryPackEditRequest:
    """
    Attributes:
        pack_id (str | Unset):
        manifest_json (str | Unset):
    """

    pack_id: str | Unset = UNSET
    manifest_json: str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        pack_id = self.pack_id

        manifest_json = self.manifest_json

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if pack_id is not UNSET:
            field_dict["PackId"] = pack_id
        if manifest_json is not UNSET:
            field_dict["ManifestJson"] = manifest_json

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        pack_id = d.pop("PackId", UNSET)

        manifest_json = d.pop("ManifestJson", UNSET)

        battery_pack_edit_request = cls(
            pack_id=pack_id,
            manifest_json=manifest_json,
        )

        battery_pack_edit_request.additional_properties = d
        return battery_pack_edit_request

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
