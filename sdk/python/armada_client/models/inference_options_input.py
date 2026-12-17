from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.inference_streaming_mode_enum import InferenceStreamingModeEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="InferenceOptionsInput")

_WIRE_NAMES = camel_names(
    "ToolsEnabled",
    "ReadOnlyTools",
    "McpToolsEnabled",
    "AllowedTools",
    "MaxIterations",
    "MaxTokens",
    "Temperature",
    "TopP",
    "RequireHarbor",
    "MaxConcurrentMissions",
    "ContextLength",
    "StreamingMode",
    "Streaming",
    "FirstResponseTimeoutMs",
    "ToolOutputWindowPercent",
    "RepeatedToolCallLimit",
)


@_attrs_define
class InferenceOptionsInput:
    """
    Attributes:
        tools_enabled (bool | Unset):
        read_only_tools (bool | Unset):
        mcp_tools_enabled (bool | Unset):
        allowed_tools (list[str] | None | Unset):
        max_iterations (int | Unset):
        max_tokens (int | None | Unset):
        temperature (float | None | Unset):
        top_p (float | None | Unset):
        require_harbor (bool | Unset):
        max_concurrent_missions (int | None | Unset):
        context_length (int | None | Unset):
        streaming_mode (InferenceStreamingModeEnum | Unset):
        streaming (bool | Unset):
        first_response_timeout_ms (int | None | Unset):
        tool_output_window_percent (int | None | Unset):
        repeated_tool_call_limit (int | None | Unset):
    """

    tools_enabled: bool | Unset = UNSET
    read_only_tools: bool | Unset = UNSET
    mcp_tools_enabled: bool | Unset = UNSET
    allowed_tools: list[str] | None | Unset = UNSET
    max_iterations: int | Unset = UNSET
    max_tokens: int | None | Unset = UNSET
    temperature: float | None | Unset = UNSET
    top_p: float | None | Unset = UNSET
    require_harbor: bool | Unset = UNSET
    max_concurrent_missions: int | None | Unset = UNSET
    context_length: int | None | Unset = UNSET
    streaming_mode: InferenceStreamingModeEnum | Unset = UNSET
    streaming: bool | Unset = UNSET
    first_response_timeout_ms: int | None | Unset = UNSET
    tool_output_window_percent: int | None | Unset = UNSET
    repeated_tool_call_limit: int | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        tools_enabled = self.tools_enabled

        read_only_tools = self.read_only_tools

        mcp_tools_enabled = self.mcp_tools_enabled

        allowed_tools: list[str] | None | Unset
        if isinstance(self.allowed_tools, Unset):
            allowed_tools = UNSET
        elif isinstance(self.allowed_tools, list):
            allowed_tools = self.allowed_tools

        else:
            allowed_tools = self.allowed_tools

        max_iterations = self.max_iterations

        max_tokens: int | None | Unset
        if isinstance(self.max_tokens, Unset):
            max_tokens = UNSET
        else:
            max_tokens = self.max_tokens

        temperature: float | None | Unset
        if isinstance(self.temperature, Unset):
            temperature = UNSET
        else:
            temperature = self.temperature

        top_p: float | None | Unset
        if isinstance(self.top_p, Unset):
            top_p = UNSET
        else:
            top_p = self.top_p

        require_harbor = self.require_harbor

        max_concurrent_missions: int | None | Unset
        if isinstance(self.max_concurrent_missions, Unset):
            max_concurrent_missions = UNSET
        else:
            max_concurrent_missions = self.max_concurrent_missions

        context_length: int | None | Unset
        if isinstance(self.context_length, Unset):
            context_length = UNSET
        else:
            context_length = self.context_length

        streaming_mode: str | Unset = UNSET
        if not isinstance(self.streaming_mode, Unset):
            streaming_mode = self.streaming_mode.value

        streaming = self.streaming

        first_response_timeout_ms: int | None | Unset
        if isinstance(self.first_response_timeout_ms, Unset):
            first_response_timeout_ms = UNSET
        else:
            first_response_timeout_ms = self.first_response_timeout_ms

        tool_output_window_percent: int | None | Unset
        if isinstance(self.tool_output_window_percent, Unset):
            tool_output_window_percent = UNSET
        else:
            tool_output_window_percent = self.tool_output_window_percent

        repeated_tool_call_limit: int | None | Unset
        if isinstance(self.repeated_tool_call_limit, Unset):
            repeated_tool_call_limit = UNSET
        else:
            repeated_tool_call_limit = self.repeated_tool_call_limit

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if tools_enabled is not UNSET:
            field_dict["ToolsEnabled"] = tools_enabled
        if read_only_tools is not UNSET:
            field_dict["ReadOnlyTools"] = read_only_tools
        if mcp_tools_enabled is not UNSET:
            field_dict["McpToolsEnabled"] = mcp_tools_enabled
        if allowed_tools is not UNSET:
            field_dict["AllowedTools"] = allowed_tools
        if max_iterations is not UNSET:
            field_dict["MaxIterations"] = max_iterations
        if max_tokens is not UNSET:
            field_dict["MaxTokens"] = max_tokens
        if temperature is not UNSET:
            field_dict["Temperature"] = temperature
        if top_p is not UNSET:
            field_dict["TopP"] = top_p
        if require_harbor is not UNSET:
            field_dict["RequireHarbor"] = require_harbor
        if max_concurrent_missions is not UNSET:
            field_dict["MaxConcurrentMissions"] = max_concurrent_missions
        if context_length is not UNSET:
            field_dict["ContextLength"] = context_length
        if streaming_mode is not UNSET:
            field_dict["StreamingMode"] = streaming_mode
        if streaming is not UNSET:
            field_dict["Streaming"] = streaming
        if first_response_timeout_ms is not UNSET:
            field_dict["FirstResponseTimeoutMs"] = first_response_timeout_ms
        if tool_output_window_percent is not UNSET:
            field_dict["ToolOutputWindowPercent"] = tool_output_window_percent
        if repeated_tool_call_limit is not UNSET:
            field_dict["RepeatedToolCallLimit"] = repeated_tool_call_limit

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        tools_enabled = d.pop("ToolsEnabled", UNSET)

        read_only_tools = d.pop("ReadOnlyTools", UNSET)

        mcp_tools_enabled = d.pop("McpToolsEnabled", UNSET)

        def _parse_allowed_tools(data: object) -> list[str] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                allowed_tools_type_0 = cast(list[str], data)

                return allowed_tools_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[str] | None | Unset, data)

        allowed_tools = _parse_allowed_tools(d.pop("AllowedTools", UNSET))

        max_iterations = d.pop("MaxIterations", UNSET)

        def _parse_max_tokens(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_tokens = _parse_max_tokens(d.pop("MaxTokens", UNSET))

        def _parse_temperature(data: object) -> float | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(float | None | Unset, data)

        temperature = _parse_temperature(d.pop("Temperature", UNSET))

        def _parse_top_p(data: object) -> float | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(float | None | Unset, data)

        top_p = _parse_top_p(d.pop("TopP", UNSET))

        require_harbor = d.pop("RequireHarbor", UNSET)

        def _parse_max_concurrent_missions(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_concurrent_missions = _parse_max_concurrent_missions(d.pop("MaxConcurrentMissions", UNSET))

        def _parse_context_length(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        context_length = _parse_context_length(d.pop("ContextLength", UNSET))

        _streaming_mode = d.pop("StreamingMode", UNSET)
        streaming_mode: InferenceStreamingModeEnum | Unset
        if isinstance(_streaming_mode, Unset):
            streaming_mode = UNSET
        else:
            streaming_mode = InferenceStreamingModeEnum(_streaming_mode)

        streaming = d.pop("Streaming", UNSET)

        def _parse_first_response_timeout_ms(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        first_response_timeout_ms = _parse_first_response_timeout_ms(d.pop("FirstResponseTimeoutMs", UNSET))

        def _parse_tool_output_window_percent(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        tool_output_window_percent = _parse_tool_output_window_percent(d.pop("ToolOutputWindowPercent", UNSET))

        def _parse_repeated_tool_call_limit(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        repeated_tool_call_limit = _parse_repeated_tool_call_limit(d.pop("RepeatedToolCallLimit", UNSET))

        inference_options_input = cls(
            tools_enabled=tools_enabled,
            read_only_tools=read_only_tools,
            mcp_tools_enabled=mcp_tools_enabled,
            allowed_tools=allowed_tools,
            max_iterations=max_iterations,
            max_tokens=max_tokens,
            temperature=temperature,
            top_p=top_p,
            require_harbor=require_harbor,
            max_concurrent_missions=max_concurrent_missions,
            context_length=context_length,
            streaming_mode=streaming_mode,
            streaming=streaming,
            first_response_timeout_ms=first_response_timeout_ms,
            tool_output_window_percent=tool_output_window_percent,
            repeated_tool_call_limit=repeated_tool_call_limit,
        )

        inference_options_input.additional_properties = d
        return inference_options_input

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
