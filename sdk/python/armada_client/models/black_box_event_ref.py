from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="BlackBoxEventRef")

_WIRE_NAMES = camel_names(
    "EventType",
    "CreatedUtc",
    "EventId",
    "Message",
)


@_attrs_define
class BlackBoxEventRef:
    """
    Attributes:
        event_type (str):
        created_utc (datetime.datetime):
        event_id (None | str | Unset):
        message (None | str | Unset):
    """

    event_type: str
    created_utc: datetime.datetime
    event_id: None | str | Unset = UNSET
    message: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        event_type = self.event_type

        created_utc = utc_text(self.created_utc)

        event_id: None | str | Unset
        if isinstance(self.event_id, Unset):
            event_id = UNSET
        else:
            event_id = self.event_id

        message: None | str | Unset
        if isinstance(self.message, Unset):
            message = UNSET
        else:
            message = self.message

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "EventType": event_type,
                "CreatedUtc": created_utc,
            }
        )
        if event_id is not UNSET:
            field_dict["EventId"] = event_id
        if message is not UNSET:
            field_dict["Message"] = message

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        event_type = d.pop("EventType")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        def _parse_event_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        event_id = _parse_event_id(d.pop("EventId", UNSET))

        def _parse_message(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        message = _parse_message(d.pop("Message", UNSET))

        black_box_event_ref = cls(
            event_type=event_type,
            created_utc=created_utc,
            event_id=event_id,
            message=message,
        )

        black_box_event_ref.additional_properties = d
        return black_box_event_ref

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
