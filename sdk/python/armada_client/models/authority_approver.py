from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.authority_approver_kind_enum import AuthorityApproverKindEnum
from ..wire import camel_names

T = TypeVar("T", bound="AuthorityApprover")

_WIRE_NAMES = camel_names(
    "Kind",
    "Id",
    "Name",
    "Because",
)


@_attrs_define
class AuthorityApprover:
    """
    Attributes:
        kind (AuthorityApproverKindEnum):
        id (str):
        name (str):
        because (str):
    """

    kind: AuthorityApproverKindEnum
    id: str
    name: str
    because: str
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        kind = self.kind.value

        id = self.id

        name = self.name

        because = self.because

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Kind": kind,
                "Id": id,
                "Name": name,
                "Because": because,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        kind = AuthorityApproverKindEnum(d.pop("Kind"))

        id = d.pop("Id")

        name = d.pop("Name")

        because = d.pop("Because")

        authority_approver = cls(
            kind=kind,
            id=id,
            name=name,
            because=because,
        )

        authority_approver.additional_properties = d
        return authority_approver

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
