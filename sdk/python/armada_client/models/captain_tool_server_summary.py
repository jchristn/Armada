from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.captain_tool_source_kind_enum import CaptainToolSourceKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="CaptainToolServerSummary")

_WIRE_NAMES = camel_names(
    "Name",
    "SourceKind",
    "Transport",
    "Target",
    "Enabled",
    "Reachable",
    "ToolCount",
    "HeaderCount",
    "EnvironmentVariableCount",
    "EnabledToolFilterCount",
    "DisabledToolFilterCount",
    "StartupTimeoutSeconds",
    "ToolTimeoutSeconds",
    "Status",
    "Url",
    "Command",
    "WorkingDirectory",
    "ErrorMessage",
)


@_attrs_define
class CaptainToolServerSummary:
    """
    Attributes:
        name (str):
        source_kind (CaptainToolSourceKindEnum):
        transport (str):
        target (str):
        enabled (bool):
        reachable (bool):
        tool_count (int):
        header_count (int):
        environment_variable_count (int):
        enabled_tool_filter_count (int):
        disabled_tool_filter_count (int):
        startup_timeout_seconds (int):
        tool_timeout_seconds (int):
        status (str):
        url (None | str | Unset):
        command (None | str | Unset):
        working_directory (None | str | Unset):
        error_message (None | str | Unset):
    """

    name: str
    source_kind: CaptainToolSourceKindEnum
    transport: str
    target: str
    enabled: bool
    reachable: bool
    tool_count: int
    header_count: int
    environment_variable_count: int
    enabled_tool_filter_count: int
    disabled_tool_filter_count: int
    startup_timeout_seconds: int
    tool_timeout_seconds: int
    status: str
    url: None | str | Unset = UNSET
    command: None | str | Unset = UNSET
    working_directory: None | str | Unset = UNSET
    error_message: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        name = self.name

        source_kind = self.source_kind.value

        transport = self.transport

        target = self.target

        enabled = self.enabled

        reachable = self.reachable

        tool_count = self.tool_count

        header_count = self.header_count

        environment_variable_count = self.environment_variable_count

        enabled_tool_filter_count = self.enabled_tool_filter_count

        disabled_tool_filter_count = self.disabled_tool_filter_count

        startup_timeout_seconds = self.startup_timeout_seconds

        tool_timeout_seconds = self.tool_timeout_seconds

        status = self.status

        url: None | str | Unset
        if isinstance(self.url, Unset):
            url = UNSET
        else:
            url = self.url

        command: None | str | Unset
        if isinstance(self.command, Unset):
            command = UNSET
        else:
            command = self.command

        working_directory: None | str | Unset
        if isinstance(self.working_directory, Unset):
            working_directory = UNSET
        else:
            working_directory = self.working_directory

        error_message: None | str | Unset
        if isinstance(self.error_message, Unset):
            error_message = UNSET
        else:
            error_message = self.error_message

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Name": name,
                "SourceKind": source_kind,
                "Transport": transport,
                "Target": target,
                "Enabled": enabled,
                "Reachable": reachable,
                "ToolCount": tool_count,
                "HeaderCount": header_count,
                "EnvironmentVariableCount": environment_variable_count,
                "EnabledToolFilterCount": enabled_tool_filter_count,
                "DisabledToolFilterCount": disabled_tool_filter_count,
                "StartupTimeoutSeconds": startup_timeout_seconds,
                "ToolTimeoutSeconds": tool_timeout_seconds,
                "Status": status,
            }
        )
        if url is not UNSET:
            field_dict["Url"] = url
        if command is not UNSET:
            field_dict["Command"] = command
        if working_directory is not UNSET:
            field_dict["WorkingDirectory"] = working_directory
        if error_message is not UNSET:
            field_dict["ErrorMessage"] = error_message

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        name = d.pop("Name")

        source_kind = CaptainToolSourceKindEnum(d.pop("SourceKind"))

        transport = d.pop("Transport")

        target = d.pop("Target")

        enabled = d.pop("Enabled")

        reachable = d.pop("Reachable")

        tool_count = d.pop("ToolCount")

        header_count = d.pop("HeaderCount")

        environment_variable_count = d.pop("EnvironmentVariableCount")

        enabled_tool_filter_count = d.pop("EnabledToolFilterCount")

        disabled_tool_filter_count = d.pop("DisabledToolFilterCount")

        startup_timeout_seconds = d.pop("StartupTimeoutSeconds")

        tool_timeout_seconds = d.pop("ToolTimeoutSeconds")

        status = d.pop("Status")

        def _parse_url(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        url = _parse_url(d.pop("Url", UNSET))

        def _parse_command(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        command = _parse_command(d.pop("Command", UNSET))

        def _parse_working_directory(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        working_directory = _parse_working_directory(d.pop("WorkingDirectory", UNSET))

        def _parse_error_message(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        error_message = _parse_error_message(d.pop("ErrorMessage", UNSET))

        captain_tool_server_summary = cls(
            name=name,
            source_kind=source_kind,
            transport=transport,
            target=target,
            enabled=enabled,
            reachable=reachable,
            tool_count=tool_count,
            header_count=header_count,
            environment_variable_count=environment_variable_count,
            enabled_tool_filter_count=enabled_tool_filter_count,
            disabled_tool_filter_count=disabled_tool_filter_count,
            startup_timeout_seconds=startup_timeout_seconds,
            tool_timeout_seconds=tool_timeout_seconds,
            status=status,
            url=url,
            command=command,
            working_directory=working_directory,
            error_message=error_message,
        )

        captain_tool_server_summary.additional_properties = d
        return captain_tool_server_summary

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
