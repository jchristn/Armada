from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.tool_server_effect_class_enum import ToolServerEffectClassEnum
from ..models.tool_server_health_enum import ToolServerHealthEnum
from ..models.tool_server_transport_enum import ToolServerTransportEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.tool_server_secret_reference import ToolServerSecretReference


T = TypeVar("T", bound="ToolServer")

_WIRE_NAMES = camel_names(
    "Id",
    "TenantId",
    "Name",
    "Transport",
    "Arguments",
    "Environment",
    "Headers",
    "AllowedTools",
    "Hosts",
    "EffectClass",
    "Health",
    "ProbedTools",
    "CreatedUtc",
    "LastUpdateUtc",
    "Description",
    "Command",
    "Url",
    "HealthMessage",
    "LastProbeUtc",
    "CreatedByUserId",
)


@_attrs_define
class ToolServer:
    """
    Attributes:
        id (str):
        tenant_id (str):
        name (str):
        transport (ToolServerTransportEnum):
        arguments (list[str]):
        environment (list[ToolServerSecretReference]):
        headers (list[ToolServerSecretReference]):
        allowed_tools (list[str]):
        hosts (list[str]):
        effect_class (ToolServerEffectClassEnum):
        health (ToolServerHealthEnum):
        probed_tools (list[str]):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        description (None | str | Unset):
        command (None | str | Unset):
        url (None | str | Unset):
        health_message (None | str | Unset):
        last_probe_utc (datetime.datetime | None | Unset):
        created_by_user_id (None | str | Unset):
    """

    id: str
    tenant_id: str
    name: str
    transport: ToolServerTransportEnum
    arguments: list[str]
    environment: list[ToolServerSecretReference]
    headers: list[ToolServerSecretReference]
    allowed_tools: list[str]
    hosts: list[str]
    effect_class: ToolServerEffectClassEnum
    health: ToolServerHealthEnum
    probed_tools: list[str]
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    description: None | str | Unset = UNSET
    command: None | str | Unset = UNSET
    url: None | str | Unset = UNSET
    health_message: None | str | Unset = UNSET
    last_probe_utc: datetime.datetime | None | Unset = UNSET
    created_by_user_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        tenant_id = self.tenant_id

        name = self.name

        transport = self.transport.value

        arguments = self.arguments

        environment = []
        for environment_item_data in self.environment:
            environment_item = environment_item_data.to_dict()
            environment.append(environment_item)

        headers = []
        for headers_item_data in self.headers:
            headers_item = headers_item_data.to_dict()
            headers.append(headers_item)

        allowed_tools = self.allowed_tools

        hosts = self.hosts

        effect_class = self.effect_class.value

        health = self.health.value

        probed_tools = self.probed_tools

        created_utc = utc_text(self.created_utc)

        last_update_utc = utc_text(self.last_update_utc)

        description: None | str | Unset
        if isinstance(self.description, Unset):
            description = UNSET
        else:
            description = self.description

        command: None | str | Unset
        if isinstance(self.command, Unset):
            command = UNSET
        else:
            command = self.command

        url: None | str | Unset
        if isinstance(self.url, Unset):
            url = UNSET
        else:
            url = self.url

        health_message: None | str | Unset
        if isinstance(self.health_message, Unset):
            health_message = UNSET
        else:
            health_message = self.health_message

        last_probe_utc: None | str | Unset
        if isinstance(self.last_probe_utc, Unset):
            last_probe_utc = UNSET
        elif isinstance(self.last_probe_utc, datetime.datetime):
            last_probe_utc = utc_text(self.last_probe_utc)
        else:
            last_probe_utc = self.last_probe_utc

        created_by_user_id: None | str | Unset
        if isinstance(self.created_by_user_id, Unset):
            created_by_user_id = UNSET
        else:
            created_by_user_id = self.created_by_user_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "TenantId": tenant_id,
                "Name": name,
                "Transport": transport,
                "Arguments": arguments,
                "Environment": environment,
                "Headers": headers,
                "AllowedTools": allowed_tools,
                "Hosts": hosts,
                "EffectClass": effect_class,
                "Health": health,
                "ProbedTools": probed_tools,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if description is not UNSET:
            field_dict["Description"] = description
        if command is not UNSET:
            field_dict["Command"] = command
        if url is not UNSET:
            field_dict["Url"] = url
        if health_message is not UNSET:
            field_dict["HealthMessage"] = health_message
        if last_probe_utc is not UNSET:
            field_dict["LastProbeUtc"] = last_probe_utc
        if created_by_user_id is not UNSET:
            field_dict["CreatedByUserId"] = created_by_user_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.tool_server_secret_reference import ToolServerSecretReference  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        tenant_id = d.pop("TenantId")

        name = d.pop("Name")

        transport = ToolServerTransportEnum(d.pop("Transport"))

        arguments = cast(list[str], d.pop("Arguments"))

        environment = []
        _environment = d.pop("Environment")
        for environment_item_data in _environment:
            environment_item = ToolServerSecretReference.from_dict(environment_item_data)

            environment.append(environment_item)

        headers = []
        _headers = d.pop("Headers")
        for headers_item_data in _headers:
            headers_item = ToolServerSecretReference.from_dict(headers_item_data)

            headers.append(headers_item)

        allowed_tools = cast(list[str], d.pop("AllowedTools"))

        hosts = cast(list[str], d.pop("Hosts"))

        effect_class = ToolServerEffectClassEnum(d.pop("EffectClass"))

        health = ToolServerHealthEnum(d.pop("Health"))

        probed_tools = cast(list[str], d.pop("ProbedTools"))

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

        def _parse_description(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        description = _parse_description(d.pop("Description", UNSET))

        def _parse_command(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        command = _parse_command(d.pop("Command", UNSET))

        def _parse_url(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        url = _parse_url(d.pop("Url", UNSET))

        def _parse_health_message(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        health_message = _parse_health_message(d.pop("HealthMessage", UNSET))

        def _parse_last_probe_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                last_probe_utc_type_0 = datetime.datetime.fromisoformat(data)

                return last_probe_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        last_probe_utc = _parse_last_probe_utc(d.pop("LastProbeUtc", UNSET))

        def _parse_created_by_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        created_by_user_id = _parse_created_by_user_id(d.pop("CreatedByUserId", UNSET))

        tool_server = cls(
            id=id,
            tenant_id=tenant_id,
            name=name,
            transport=transport,
            arguments=arguments,
            environment=environment,
            headers=headers,
            allowed_tools=allowed_tools,
            hosts=hosts,
            effect_class=effect_class,
            health=health,
            probed_tools=probed_tools,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            description=description,
            command=command,
            url=url,
            health_message=health_message,
            last_probe_utc=last_probe_utc,
            created_by_user_id=created_by_user_id,
        )

        tool_server.additional_properties = d
        return tool_server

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
