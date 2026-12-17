from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="AskTurnProgress")

_WIRE_NAMES = camel_names(
    "TurnId",
    "Text",
    "ThinkingText",
    "ToolCallCount",
    "StartedUtc",
    "MessageId",
)


@_attrs_define
class AskTurnProgress:
    """
    Attributes:
        turn_id (str):
        text (str):
        thinking_text (str):
        tool_call_count (int):
        started_utc (datetime.datetime):
        message_id (None | str | Unset):
    """

    turn_id: str
    text: str
    thinking_text: str
    tool_call_count: int
    started_utc: datetime.datetime
    message_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        turn_id = self.turn_id

        text = self.text

        thinking_text = self.thinking_text

        tool_call_count = self.tool_call_count

        started_utc = utc_text(self.started_utc)

        message_id: None | str | Unset
        if isinstance(self.message_id, Unset):
            message_id = UNSET
        else:
            message_id = self.message_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "TurnId": turn_id,
                "Text": text,
                "ThinkingText": thinking_text,
                "ToolCallCount": tool_call_count,
                "StartedUtc": started_utc,
            }
        )
        if message_id is not UNSET:
            field_dict["MessageId"] = message_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        turn_id = d.pop("TurnId")

        text = d.pop("Text")

        thinking_text = d.pop("ThinkingText")

        tool_call_count = d.pop("ToolCallCount")

        started_utc = datetime.datetime.fromisoformat(d.pop("StartedUtc"))

        def _parse_message_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        message_id = _parse_message_id(d.pop("MessageId", UNSET))

        ask_turn_progress = cls(
            turn_id=turn_id,
            text=text,
            thinking_text=thinking_text,
            tool_call_count=tool_call_count,
            started_utc=started_utc,
            message_id=message_id,
        )

        ask_turn_progress.additional_properties = d
        return ask_turn_progress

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
