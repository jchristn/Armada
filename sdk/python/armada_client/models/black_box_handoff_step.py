from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.black_box_timeline_source_enum import BlackBoxTimelineSourceEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="BlackBoxHandoffStep")

_WIRE_NAMES = camel_names(
    "TimestampUtc",
    "Source",
    "Kind",
    "Message",
    "EntityId",
)


@_attrs_define
class BlackBoxHandoffStep:
    """
    Attributes:
        timestamp_utc (datetime.datetime):
        source (BlackBoxTimelineSourceEnum):
        kind (str):
        message (None | str | Unset):
        entity_id (None | str | Unset):
    """

    timestamp_utc: datetime.datetime
    source: BlackBoxTimelineSourceEnum
    kind: str
    message: None | str | Unset = UNSET
    entity_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        timestamp_utc = utc_text(self.timestamp_utc)

        source = self.source.value

        kind = self.kind

        message: None | str | Unset
        if isinstance(self.message, Unset):
            message = UNSET
        else:
            message = self.message

        entity_id: None | str | Unset
        if isinstance(self.entity_id, Unset):
            entity_id = UNSET
        else:
            entity_id = self.entity_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "TimestampUtc": timestamp_utc,
                "Source": source,
                "Kind": kind,
            }
        )
        if message is not UNSET:
            field_dict["Message"] = message
        if entity_id is not UNSET:
            field_dict["EntityId"] = entity_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        timestamp_utc = datetime.datetime.fromisoformat(d.pop("TimestampUtc"))

        source = BlackBoxTimelineSourceEnum(d.pop("Source"))

        kind = d.pop("Kind")

        def _parse_message(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        message = _parse_message(d.pop("Message", UNSET))

        def _parse_entity_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        entity_id = _parse_entity_id(d.pop("EntityId", UNSET))

        black_box_handoff_step = cls(
            timestamp_utc=timestamp_utc,
            source=source,
            kind=kind,
            message=message,
            entity_id=entity_id,
        )

        black_box_handoff_step.additional_properties = d
        return black_box_handoff_step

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
