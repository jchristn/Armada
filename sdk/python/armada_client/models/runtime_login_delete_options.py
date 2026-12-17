from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="RuntimeLoginDeleteOptions")

_WIRE_NAMES = camel_names(
    "ReplacementLoginId",
    "Unbind",
)


@_attrs_define
class RuntimeLoginDeleteOptions:
    """
    Attributes:
        replacement_login_id (None | str | Unset):
        unbind (bool | Unset):
    """

    replacement_login_id: None | str | Unset = UNSET
    unbind: bool | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        replacement_login_id: None | str | Unset
        if isinstance(self.replacement_login_id, Unset):
            replacement_login_id = UNSET
        else:
            replacement_login_id = self.replacement_login_id

        unbind = self.unbind

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if replacement_login_id is not UNSET:
            field_dict["ReplacementLoginId"] = replacement_login_id
        if unbind is not UNSET:
            field_dict["Unbind"] = unbind

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_replacement_login_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        replacement_login_id = _parse_replacement_login_id(d.pop("ReplacementLoginId", UNSET))

        unbind = d.pop("Unbind", UNSET)

        runtime_login_delete_options = cls(
            replacement_login_id=replacement_login_id,
            unbind=unbind,
        )

        runtime_login_delete_options.additional_properties = d
        return runtime_login_delete_options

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
