from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.release_approval_line_kind_enum import ReleaseApprovalLineKindEnum
from ..wire import camel_names

T = TypeVar("T", bound="ReleaseChange")

_WIRE_NAMES = camel_names(
    "Kind",
    "Subject",
    "CommitHash",
)


@_attrs_define
class ReleaseChange:
    """
    Attributes:
        kind (ReleaseApprovalLineKindEnum):
        subject (str):
        commit_hash (str):
    """

    kind: ReleaseApprovalLineKindEnum
    subject: str
    commit_hash: str
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        kind = self.kind.value

        subject = self.subject

        commit_hash = self.commit_hash

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Kind": kind,
                "Subject": subject,
                "CommitHash": commit_hash,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        kind = ReleaseApprovalLineKindEnum(d.pop("Kind"))

        subject = d.pop("Subject")

        commit_hash = d.pop("CommitHash")

        release_change = cls(
            kind=kind,
            subject=subject,
            commit_hash=commit_hash,
        )

        release_change.additional_properties = d
        return release_change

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
