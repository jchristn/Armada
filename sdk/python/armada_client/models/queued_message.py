from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names, utc_text

T = TypeVar("T", bound="QueuedMessage")

_WIRE_NAMES = camel_names(
    "ItemId",
    "MessageId",
    "Position",
    "CreatedUtc",
)


@_attrs_define
class QueuedMessage:
    """
    Attributes:
        item_id (str):
        message_id (str):
        position (int):
        created_utc (datetime.datetime):
    """

    item_id: str
    message_id: str
    position: int
    created_utc: datetime.datetime
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        item_id = self.item_id

        message_id = self.message_id

        position = self.position

        created_utc = utc_text(self.created_utc)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "ItemId": item_id,
                "MessageId": message_id,
                "Position": position,
                "CreatedUtc": created_utc,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        item_id = d.pop("ItemId")

        message_id = d.pop("MessageId")

        position = d.pop("Position")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        queued_message = cls(
            item_id=item_id,
            message_id=message_id,
            position=position,
            created_utc=created_utc,
        )

        queued_message.additional_properties = d
        return queued_message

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
