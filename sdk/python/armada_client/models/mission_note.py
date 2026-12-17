from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.mission_note_kind_enum import MissionNoteKindEnum
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="MissionNote")

_WIRE_NAMES = camel_names(
    "Kind",
    "Body",
    "UpdatedUtc",
)


@_attrs_define
class MissionNote:
    """
    Attributes:
        kind (MissionNoteKindEnum):
        body (str):
        updated_utc (datetime.datetime):
    """

    kind: MissionNoteKindEnum
    body: str
    updated_utc: datetime.datetime
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        kind = self.kind.value

        body = self.body

        updated_utc = utc_text(self.updated_utc)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Kind": kind,
                "Body": body,
                "UpdatedUtc": updated_utc,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        kind = MissionNoteKindEnum(d.pop("Kind"))

        body = d.pop("Body")

        updated_utc = datetime.datetime.fromisoformat(d.pop("UpdatedUtc"))

        mission_note = cls(
            kind=kind,
            body=body,
            updated_utc=updated_utc,
        )

        mission_note.additional_properties = d
        return mission_note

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
