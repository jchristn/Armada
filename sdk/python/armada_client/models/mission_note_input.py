from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.mission_note_kind_enum import MissionNoteKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="MissionNoteInput")

_WIRE_NAMES = camel_names(
    "Kind",
    "Body",
    "UpdatedUtc",
)


@_attrs_define
class MissionNoteInput:
    """
    Attributes:
        kind (MissionNoteKindEnum | Unset):
        body (str | Unset):
        updated_utc (datetime.datetime | Unset):
    """

    kind: MissionNoteKindEnum | Unset = UNSET
    body: str | Unset = UNSET
    updated_utc: datetime.datetime | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        kind: str | Unset = UNSET
        if not isinstance(self.kind, Unset):
            kind = self.kind.value

        body = self.body

        updated_utc: str | Unset = UNSET
        if not isinstance(self.updated_utc, Unset):
            updated_utc = utc_text(self.updated_utc)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if kind is not UNSET:
            field_dict["Kind"] = kind
        if body is not UNSET:
            field_dict["Body"] = body
        if updated_utc is not UNSET:
            field_dict["UpdatedUtc"] = updated_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        _kind = d.pop("Kind", UNSET)
        kind: MissionNoteKindEnum | Unset
        if isinstance(_kind, Unset):
            kind = UNSET
        else:
            kind = MissionNoteKindEnum(_kind)

        body = d.pop("Body", UNSET)

        _updated_utc = d.pop("UpdatedUtc", UNSET)
        updated_utc: datetime.datetime | Unset
        if isinstance(_updated_utc, Unset):
            updated_utc = UNSET
        else:
            updated_utc = datetime.datetime.fromisoformat(_updated_utc)

        mission_note_input = cls(
            kind=kind,
            body=body,
            updated_utc=updated_utc,
        )

        mission_note_input.additional_properties = d
        return mission_note_input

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
