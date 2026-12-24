from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.authority_scope_kind_enum import AuthorityScopeKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="AuthorityPlace")

_WIRE_NAMES = camel_names(
    "Kind",
    "Value",
    "Name",
)


@_attrs_define
class AuthorityPlace:
    """
    Attributes:
        kind (AuthorityScopeKindEnum):
        value (str):
        name (None | str | Unset):
    """

    kind: AuthorityScopeKindEnum
    value: str
    name: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        kind = self.kind.value

        value = self.value

        name: None | str | Unset
        if isinstance(self.name, Unset):
            name = UNSET
        else:
            name = self.name

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Kind": kind,
                "Value": value,
            }
        )
        if name is not UNSET:
            field_dict["Name"] = name

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        kind = AuthorityScopeKindEnum(d.pop("Kind"))

        value = d.pop("Value")

        def _parse_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        name = _parse_name(d.pop("Name", UNSET))

        authority_place = cls(
            kind=kind,
            value=value,
            name=name,
        )

        authority_place.additional_properties = d
        return authority_place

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
