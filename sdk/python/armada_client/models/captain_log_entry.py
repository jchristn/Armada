from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="CaptainLogEntry")

_WIRE_NAMES = camel_names(
    "Text",
    "IsToolCall",
    "Redacted",
    "Truncated",
    "ToolName",
)


@_attrs_define
class CaptainLogEntry:
    """
    Attributes:
        text (str):
        is_tool_call (bool):
        redacted (bool):
        truncated (bool):
        tool_name (None | str | Unset):
    """

    text: str
    is_tool_call: bool
    redacted: bool
    truncated: bool
    tool_name: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        text = self.text

        is_tool_call = self.is_tool_call

        redacted = self.redacted

        truncated = self.truncated

        tool_name: None | str | Unset
        if isinstance(self.tool_name, Unset):
            tool_name = UNSET
        else:
            tool_name = self.tool_name

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Text": text,
                "IsToolCall": is_tool_call,
                "Redacted": redacted,
                "Truncated": truncated,
            }
        )
        if tool_name is not UNSET:
            field_dict["ToolName"] = tool_name

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        text = d.pop("Text")

        is_tool_call = d.pop("IsToolCall")

        redacted = d.pop("Redacted")

        truncated = d.pop("Truncated")

        def _parse_tool_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tool_name = _parse_tool_name(d.pop("ToolName", UNSET))

        captain_log_entry = cls(
            text=text,
            is_tool_call=is_tool_call,
            redacted=redacted,
            truncated=truncated,
            tool_name=tool_name,
        )

        captain_log_entry.additional_properties = d
        return captain_log_entry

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
