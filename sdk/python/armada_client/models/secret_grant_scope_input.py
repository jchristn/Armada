from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.secret_grant_scope_kind_enum import SecretGrantScopeKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="SecretGrantScopeInput")

_WIRE_NAMES = camel_names(
    "Kind",
    "Value",
)


@_attrs_define
class SecretGrantScopeInput:
    """
    Attributes:
        kind (SecretGrantScopeKindEnum | Unset):
        value (str | Unset):
    """

    kind: SecretGrantScopeKindEnum | Unset = UNSET
    value: str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        kind: str | Unset = UNSET
        if not isinstance(self.kind, Unset):
            kind = self.kind.value

        value = self.value

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if kind is not UNSET:
            field_dict["Kind"] = kind
        if value is not UNSET:
            field_dict["Value"] = value

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        _kind = d.pop("Kind", UNSET)
        kind: SecretGrantScopeKindEnum | Unset
        if isinstance(_kind, Unset):
            kind = UNSET
        else:
            kind = SecretGrantScopeKindEnum(_kind)

        value = d.pop("Value", UNSET)

        secret_grant_scope_input = cls(
            kind=kind,
            value=value,
        )

        secret_grant_scope_input.additional_properties = d
        return secret_grant_scope_input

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
