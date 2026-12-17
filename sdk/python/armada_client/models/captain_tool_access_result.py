from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.agent_runtime_enum import AgentRuntimeEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.captain_tool_server_summary import CaptainToolServerSummary
    from ..models.enumeration_result_of_captain_tool_summary import EnumerationResultOfCaptainToolSummary


T = TypeVar("T", bound="CaptainToolAccessResult")

_WIRE_NAMES = camel_names(
    "CaptainId",
    "CaptainName",
    "ToolsAccessible",
    "AvailabilityVerified",
    "AvailabilitySource",
    "Summary",
    "ArmadaToolCount",
    "ConfiguredServerCount",
    "AskApprovalGated",
    "ReachableServerCount",
    "Servers",
    "ToolCount",
    "McpToolCount",
    "RuntimeBuiltInToolCount",
    "SnapshotUtc",
    "Tools",
    "Runtime",
    "EndpointName",
    "ToolsEnabled",
    "EffectiveToolCount",
)


@_attrs_define
class CaptainToolAccessResult:
    """
    Attributes:
        captain_id (str):
        captain_name (str):
        tools_accessible (bool):
        availability_verified (bool):
        availability_source (str):
        summary (str):
        armada_tool_count (int):
        configured_server_count (int):
        ask_approval_gated (bool):
        reachable_server_count (int):
        servers (list[CaptainToolServerSummary]):
        tool_count (int):
        mcp_tool_count (int):
        runtime_built_in_tool_count (int):
        snapshot_utc (datetime.datetime):
        tools (EnumerationResultOfCaptainToolSummary):
        runtime (AgentRuntimeEnum | None | Unset):
        endpoint_name (None | str | Unset):
        tools_enabled (bool | None | Unset):
        effective_tool_count (int | None | Unset):
    """

    captain_id: str
    captain_name: str
    tools_accessible: bool
    availability_verified: bool
    availability_source: str
    summary: str
    armada_tool_count: int
    configured_server_count: int
    ask_approval_gated: bool
    reachable_server_count: int
    servers: list[CaptainToolServerSummary]
    tool_count: int
    mcp_tool_count: int
    runtime_built_in_tool_count: int
    snapshot_utc: datetime.datetime
    tools: EnumerationResultOfCaptainToolSummary
    runtime: AgentRuntimeEnum | None | Unset = UNSET
    endpoint_name: None | str | Unset = UNSET
    tools_enabled: bool | None | Unset = UNSET
    effective_tool_count: int | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        captain_id = self.captain_id

        captain_name = self.captain_name

        tools_accessible = self.tools_accessible

        availability_verified = self.availability_verified

        availability_source = self.availability_source

        summary = self.summary

        armada_tool_count = self.armada_tool_count

        configured_server_count = self.configured_server_count

        ask_approval_gated = self.ask_approval_gated

        reachable_server_count = self.reachable_server_count

        servers = []
        for servers_item_data in self.servers:
            servers_item = servers_item_data.to_dict()
            servers.append(servers_item)

        tool_count = self.tool_count

        mcp_tool_count = self.mcp_tool_count

        runtime_built_in_tool_count = self.runtime_built_in_tool_count

        snapshot_utc = utc_text(self.snapshot_utc)

        tools = self.tools.to_dict()

        runtime: None | str | Unset
        if isinstance(self.runtime, Unset):
            runtime = UNSET
        elif isinstance(self.runtime, AgentRuntimeEnum):
            runtime = self.runtime.value
        else:
            runtime = self.runtime

        endpoint_name: None | str | Unset
        if isinstance(self.endpoint_name, Unset):
            endpoint_name = UNSET
        else:
            endpoint_name = self.endpoint_name

        tools_enabled: bool | None | Unset
        if isinstance(self.tools_enabled, Unset):
            tools_enabled = UNSET
        else:
            tools_enabled = self.tools_enabled

        effective_tool_count: int | None | Unset
        if isinstance(self.effective_tool_count, Unset):
            effective_tool_count = UNSET
        else:
            effective_tool_count = self.effective_tool_count

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "CaptainId": captain_id,
                "CaptainName": captain_name,
                "ToolsAccessible": tools_accessible,
                "AvailabilityVerified": availability_verified,
                "AvailabilitySource": availability_source,
                "Summary": summary,
                "ArmadaToolCount": armada_tool_count,
                "ConfiguredServerCount": configured_server_count,
                "AskApprovalGated": ask_approval_gated,
                "ReachableServerCount": reachable_server_count,
                "Servers": servers,
                "ToolCount": tool_count,
                "McpToolCount": mcp_tool_count,
                "RuntimeBuiltInToolCount": runtime_built_in_tool_count,
                "SnapshotUtc": snapshot_utc,
                "Tools": tools,
            }
        )
        if runtime is not UNSET:
            field_dict["Runtime"] = runtime
        if endpoint_name is not UNSET:
            field_dict["EndpointName"] = endpoint_name
        if tools_enabled is not UNSET:
            field_dict["ToolsEnabled"] = tools_enabled
        if effective_tool_count is not UNSET:
            field_dict["EffectiveToolCount"] = effective_tool_count

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.captain_tool_server_summary import CaptainToolServerSummary  # noqa: PLC0415
        from ..models.enumeration_result_of_captain_tool_summary import EnumerationResultOfCaptainToolSummary  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        captain_id = d.pop("CaptainId")

        captain_name = d.pop("CaptainName")

        tools_accessible = d.pop("ToolsAccessible")

        availability_verified = d.pop("AvailabilityVerified")

        availability_source = d.pop("AvailabilitySource")

        summary = d.pop("Summary")

        armada_tool_count = d.pop("ArmadaToolCount")

        configured_server_count = d.pop("ConfiguredServerCount")

        ask_approval_gated = d.pop("AskApprovalGated")

        reachable_server_count = d.pop("ReachableServerCount")

        servers = []
        _servers = d.pop("Servers")
        for servers_item_data in _servers:
            servers_item = CaptainToolServerSummary.from_dict(servers_item_data)

            servers.append(servers_item)

        tool_count = d.pop("ToolCount")

        mcp_tool_count = d.pop("McpToolCount")

        runtime_built_in_tool_count = d.pop("RuntimeBuiltInToolCount")

        snapshot_utc = datetime.datetime.fromisoformat(d.pop("SnapshotUtc"))

        tools = EnumerationResultOfCaptainToolSummary.from_dict(d.pop("Tools"))

        def _parse_runtime(data: object) -> AgentRuntimeEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                runtime_type_0 = AgentRuntimeEnum(data)

                return runtime_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(AgentRuntimeEnum | None | Unset, data)

        runtime = _parse_runtime(d.pop("Runtime", UNSET))

        def _parse_endpoint_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        endpoint_name = _parse_endpoint_name(d.pop("EndpointName", UNSET))

        def _parse_tools_enabled(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        tools_enabled = _parse_tools_enabled(d.pop("ToolsEnabled", UNSET))

        def _parse_effective_tool_count(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        effective_tool_count = _parse_effective_tool_count(d.pop("EffectiveToolCount", UNSET))

        captain_tool_access_result = cls(
            captain_id=captain_id,
            captain_name=captain_name,
            tools_accessible=tools_accessible,
            availability_verified=availability_verified,
            availability_source=availability_source,
            summary=summary,
            armada_tool_count=armada_tool_count,
            configured_server_count=configured_server_count,
            ask_approval_gated=ask_approval_gated,
            reachable_server_count=reachable_server_count,
            servers=servers,
            tool_count=tool_count,
            mcp_tool_count=mcp_tool_count,
            runtime_built_in_tool_count=runtime_built_in_tool_count,
            snapshot_utc=snapshot_utc,
            tools=tools,
            runtime=runtime,
            endpoint_name=endpoint_name,
            tools_enabled=tools_enabled,
            effective_tool_count=effective_tool_count,
        )

        captain_tool_access_result.additional_properties = d
        return captain_tool_access_result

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
