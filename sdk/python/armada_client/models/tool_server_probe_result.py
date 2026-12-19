from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.tool_server_health_enum import ToolServerHealthEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="ToolServerProbeResult")

_WIRE_NAMES = camel_names(
    "ToolServerId",
    "Health",
    "Tools",
    "ProbedUtc",
    "DurationMs",
    "Message",
)


@_attrs_define
class ToolServerProbeResult:
    """
    Attributes:
        tool_server_id (str):
        health (ToolServerHealthEnum):
        tools (list[str]):
        probed_utc (datetime.datetime):
        duration_ms (int):
        message (None | str | Unset):
    """

    tool_server_id: str
    health: ToolServerHealthEnum
    tools: list[str]
    probed_utc: datetime.datetime
    duration_ms: int
    message: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        tool_server_id = self.tool_server_id

        health = self.health.value

        tools = self.tools

        probed_utc = utc_text(self.probed_utc)

        duration_ms = self.duration_ms

        message: None | str | Unset
        if isinstance(self.message, Unset):
            message = UNSET
        else:
            message = self.message

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "ToolServerId": tool_server_id,
                "Health": health,
                "Tools": tools,
                "ProbedUtc": probed_utc,
                "DurationMs": duration_ms,
            }
        )
        if message is not UNSET:
            field_dict["Message"] = message

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        tool_server_id = d.pop("ToolServerId")

        health = ToolServerHealthEnum(d.pop("Health"))

        tools = cast(list[str], d.pop("Tools"))

        probed_utc = datetime.datetime.fromisoformat(d.pop("ProbedUtc"))

        duration_ms = d.pop("DurationMs")

        def _parse_message(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        message = _parse_message(d.pop("Message", UNSET))

        tool_server_probe_result = cls(
            tool_server_id=tool_server_id,
            health=health,
            tools=tools,
            probed_utc=probed_utc,
            duration_ms=duration_ms,
            message=message,
        )

        tool_server_probe_result.additional_properties = d
        return tool_server_probe_result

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
