from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.tool_server_effect_class_enum import ToolServerEffectClassEnum
from ..models.tool_server_transport_enum import ToolServerTransportEnum
from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.tool_server_secret_reference_input import ToolServerSecretReferenceInput


T = TypeVar("T", bound="ToolServerRequest")

_WIRE_NAMES = camel_names(
    "Name",
    "Description",
    "Transport",
    "Command",
    "Arguments",
    "Url",
    "Environment",
    "Headers",
    "AllowedTools",
    "Hosts",
    "EffectClass",
)


@_attrs_define
class ToolServerRequest:
    """
    Attributes:
        name (None | str | Unset):
        description (None | str | Unset):
        transport (None | ToolServerTransportEnum | Unset):
        command (None | str | Unset):
        arguments (list[str] | None | Unset):
        url (None | str | Unset):
        environment (list[ToolServerSecretReferenceInput] | None | Unset):
        headers (list[ToolServerSecretReferenceInput] | None | Unset):
        allowed_tools (list[str] | None | Unset):
        hosts (list[str] | None | Unset):
        effect_class (None | ToolServerEffectClassEnum | Unset):
    """

    name: None | str | Unset = UNSET
    description: None | str | Unset = UNSET
    transport: None | ToolServerTransportEnum | Unset = UNSET
    command: None | str | Unset = UNSET
    arguments: list[str] | None | Unset = UNSET
    url: None | str | Unset = UNSET
    environment: list[ToolServerSecretReferenceInput] | None | Unset = UNSET
    headers: list[ToolServerSecretReferenceInput] | None | Unset = UNSET
    allowed_tools: list[str] | None | Unset = UNSET
    hosts: list[str] | None | Unset = UNSET
    effect_class: None | ToolServerEffectClassEnum | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        name: None | str | Unset
        if isinstance(self.name, Unset):
            name = UNSET
        else:
            name = self.name

        description: None | str | Unset
        if isinstance(self.description, Unset):
            description = UNSET
        else:
            description = self.description

        transport: None | str | Unset
        if isinstance(self.transport, Unset):
            transport = UNSET
        elif isinstance(self.transport, ToolServerTransportEnum):
            transport = self.transport.value
        else:
            transport = self.transport

        command: None | str | Unset
        if isinstance(self.command, Unset):
            command = UNSET
        else:
            command = self.command

        arguments: list[str] | None | Unset
        if isinstance(self.arguments, Unset):
            arguments = UNSET
        elif isinstance(self.arguments, list):
            arguments = self.arguments

        else:
            arguments = self.arguments

        url: None | str | Unset
        if isinstance(self.url, Unset):
            url = UNSET
        else:
            url = self.url

        environment: list[dict[str, Any]] | None | Unset
        if isinstance(self.environment, Unset):
            environment = UNSET
        elif isinstance(self.environment, list):
            environment = []
            for environment_type_0_item_data in self.environment:
                environment_type_0_item = environment_type_0_item_data.to_dict()
                environment.append(environment_type_0_item)

        else:
            environment = self.environment

        headers: list[dict[str, Any]] | None | Unset
        if isinstance(self.headers, Unset):
            headers = UNSET
        elif isinstance(self.headers, list):
            headers = []
            for headers_type_0_item_data in self.headers:
                headers_type_0_item = headers_type_0_item_data.to_dict()
                headers.append(headers_type_0_item)

        else:
            headers = self.headers

        allowed_tools: list[str] | None | Unset
        if isinstance(self.allowed_tools, Unset):
            allowed_tools = UNSET
        elif isinstance(self.allowed_tools, list):
            allowed_tools = self.allowed_tools

        else:
            allowed_tools = self.allowed_tools

        hosts: list[str] | None | Unset
        if isinstance(self.hosts, Unset):
            hosts = UNSET
        elif isinstance(self.hosts, list):
            hosts = self.hosts

        else:
            hosts = self.hosts

        effect_class: None | str | Unset
        if isinstance(self.effect_class, Unset):
            effect_class = UNSET
        elif isinstance(self.effect_class, ToolServerEffectClassEnum):
            effect_class = self.effect_class.value
        else:
            effect_class = self.effect_class

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if name is not UNSET:
            field_dict["Name"] = name
        if description is not UNSET:
            field_dict["Description"] = description
        if transport is not UNSET:
            field_dict["Transport"] = transport
        if command is not UNSET:
            field_dict["Command"] = command
        if arguments is not UNSET:
            field_dict["Arguments"] = arguments
        if url is not UNSET:
            field_dict["Url"] = url
        if environment is not UNSET:
            field_dict["Environment"] = environment
        if headers is not UNSET:
            field_dict["Headers"] = headers
        if allowed_tools is not UNSET:
            field_dict["AllowedTools"] = allowed_tools
        if hosts is not UNSET:
            field_dict["Hosts"] = hosts
        if effect_class is not UNSET:
            field_dict["EffectClass"] = effect_class

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.tool_server_secret_reference_input import ToolServerSecretReferenceInput  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        name = _parse_name(d.pop("Name", UNSET))

        def _parse_description(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        description = _parse_description(d.pop("Description", UNSET))

        def _parse_transport(data: object) -> None | ToolServerTransportEnum | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                transport_type_0 = ToolServerTransportEnum(data)

                return transport_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | ToolServerTransportEnum | Unset, data)

        transport = _parse_transport(d.pop("Transport", UNSET))

        def _parse_command(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        command = _parse_command(d.pop("Command", UNSET))

        def _parse_arguments(data: object) -> list[str] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                arguments_type_0 = cast(list[str], data)

                return arguments_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[str] | None | Unset, data)

        arguments = _parse_arguments(d.pop("Arguments", UNSET))

        def _parse_url(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        url = _parse_url(d.pop("Url", UNSET))

        def _parse_environment(data: object) -> list[ToolServerSecretReferenceInput] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                environment_type_0 = []
                _environment_type_0 = data
                for environment_type_0_item_data in _environment_type_0:
                    environment_type_0_item = ToolServerSecretReferenceInput.from_dict(environment_type_0_item_data)

                    environment_type_0.append(environment_type_0_item)

                return environment_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[ToolServerSecretReferenceInput] | None | Unset, data)

        environment = _parse_environment(d.pop("Environment", UNSET))

        def _parse_headers(data: object) -> list[ToolServerSecretReferenceInput] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                headers_type_0 = []
                _headers_type_0 = data
                for headers_type_0_item_data in _headers_type_0:
                    headers_type_0_item = ToolServerSecretReferenceInput.from_dict(headers_type_0_item_data)

                    headers_type_0.append(headers_type_0_item)

                return headers_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[ToolServerSecretReferenceInput] | None | Unset, data)

        headers = _parse_headers(d.pop("Headers", UNSET))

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

        def _parse_hosts(data: object) -> list[str] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                hosts_type_0 = cast(list[str], data)

                return hosts_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[str] | None | Unset, data)

        hosts = _parse_hosts(d.pop("Hosts", UNSET))

        def _parse_effect_class(data: object) -> None | ToolServerEffectClassEnum | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                effect_class_type_0 = ToolServerEffectClassEnum(data)

                return effect_class_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | ToolServerEffectClassEnum | Unset, data)

        effect_class = _parse_effect_class(d.pop("EffectClass", UNSET))

        tool_server_request = cls(
            name=name,
            description=description,
            transport=transport,
            command=command,
            arguments=arguments,
            url=url,
            environment=environment,
            headers=headers,
            allowed_tools=allowed_tools,
            hosts=hosts,
            effect_class=effect_class,
        )

        tool_server_request.additional_properties = d
        return tool_server_request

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
