from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="ModelProfileToolConfiguration")

_WIRE_NAMES = camel_names(
    "Tools",
    "Mcp",
)


@_attrs_define
class ModelProfileToolConfiguration:
    """
    Attributes:
        tools (bool | None | Unset):
        mcp (bool | None | Unset):
    """

    tools: bool | None | Unset = UNSET
    mcp: bool | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        tools: bool | None | Unset
        if isinstance(self.tools, Unset):
            tools = UNSET
        else:
            tools = self.tools

        mcp: bool | None | Unset
        if isinstance(self.mcp, Unset):
            mcp = UNSET
        else:
            mcp = self.mcp

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if tools is not UNSET:
            field_dict["Tools"] = tools
        if mcp is not UNSET:
            field_dict["Mcp"] = mcp

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_tools(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        tools = _parse_tools(d.pop("Tools", UNSET))

        def _parse_mcp(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        mcp = _parse_mcp(d.pop("Mcp", UNSET))

        model_profile_tool_configuration = cls(
            tools=tools,
            mcp=mcp,
        )

        model_profile_tool_configuration.additional_properties = d
        return model_profile_tool_configuration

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
