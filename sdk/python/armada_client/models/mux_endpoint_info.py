from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.mux_endpoint_info_headers import MuxEndpointInfoHeaders


T = TypeVar("T", bound="MuxEndpointInfo")

_WIRE_NAMES = camel_names(
    "Name",
    "AdapterType",
    "BaseUrl",
    "Model",
    "IsDefault",
    "MaxTokens",
    "Temperature",
    "ContextWindow",
    "TimeoutMs",
    "ToolsEnabled",
    "HeaderNames",
    "Headers",
)


@_attrs_define
class MuxEndpointInfo:
    """
    Attributes:
        name (str):
        adapter_type (str):
        base_url (str):
        model (str):
        is_default (bool):
        max_tokens (int):
        temperature (float):
        context_window (int):
        timeout_ms (int):
        tools_enabled (bool):
        header_names (list[str]):
        headers (MuxEndpointInfoHeaders):
    """

    name: str
    adapter_type: str
    base_url: str
    model: str
    is_default: bool
    max_tokens: int
    temperature: float
    context_window: int
    timeout_ms: int
    tools_enabled: bool
    header_names: list[str]
    headers: MuxEndpointInfoHeaders
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        name = self.name

        adapter_type = self.adapter_type

        base_url = self.base_url

        model = self.model

        is_default = self.is_default

        max_tokens = self.max_tokens

        temperature = self.temperature

        context_window = self.context_window

        timeout_ms = self.timeout_ms

        tools_enabled = self.tools_enabled

        header_names = self.header_names

        headers = self.headers.to_dict()

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Name": name,
                "AdapterType": adapter_type,
                "BaseUrl": base_url,
                "Model": model,
                "IsDefault": is_default,
                "MaxTokens": max_tokens,
                "Temperature": temperature,
                "ContextWindow": context_window,
                "TimeoutMs": timeout_ms,
                "ToolsEnabled": tools_enabled,
                "HeaderNames": header_names,
                "Headers": headers,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.mux_endpoint_info_headers import MuxEndpointInfoHeaders  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        name = d.pop("Name")

        adapter_type = d.pop("AdapterType")

        base_url = d.pop("BaseUrl")

        model = d.pop("Model")

        is_default = d.pop("IsDefault")

        max_tokens = d.pop("MaxTokens")

        temperature = d.pop("Temperature")

        context_window = d.pop("ContextWindow")

        timeout_ms = d.pop("TimeoutMs")

        tools_enabled = d.pop("ToolsEnabled")

        header_names = cast(list[str], d.pop("HeaderNames"))

        headers = MuxEndpointInfoHeaders.from_dict(d.pop("Headers"))

        mux_endpoint_info = cls(
            name=name,
            adapter_type=adapter_type,
            base_url=base_url,
            model=model,
            is_default=is_default,
            max_tokens=max_tokens,
            temperature=temperature,
            context_window=context_window,
            timeout_ms=timeout_ms,
            tools_enabled=tools_enabled,
            header_names=header_names,
            headers=headers,
        )

        mux_endpoint_info.additional_properties = d
        return mux_endpoint_info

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
