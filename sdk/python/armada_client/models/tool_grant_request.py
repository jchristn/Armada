from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="ToolGrantRequest")

_WIRE_NAMES = camel_names(
    "ToolServerId",
)


@_attrs_define
class ToolGrantRequest:
    """
    Attributes:
        tool_server_id (None | str | Unset):
    """

    tool_server_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        tool_server_id: None | str | Unset
        if isinstance(self.tool_server_id, Unset):
            tool_server_id = UNSET
        else:
            tool_server_id = self.tool_server_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if tool_server_id is not UNSET:
            field_dict["ToolServerId"] = tool_server_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_tool_server_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tool_server_id = _parse_tool_server_id(d.pop("ToolServerId", UNSET))

        tool_grant_request = cls(
            tool_server_id=tool_server_id,
        )

        tool_grant_request.additional_properties = d
        return tool_grant_request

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
