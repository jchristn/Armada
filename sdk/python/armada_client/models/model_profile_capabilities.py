from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="ModelProfileCapabilities")

_WIRE_NAMES = camel_names(
    "ToolsAvailable",
    "McpAvailable",
    "ProbedToolsAvailable",
    "ProbedMcpAvailable",
    "ProbedUtc",
    "EffectiveToolsAvailable",
    "EffectiveMcpAvailable",
)


@_attrs_define
class ModelProfileCapabilities:
    """
    Attributes:
        tools_available (bool | None | Unset):
        mcp_available (bool | None | Unset):
        probed_tools_available (bool | None | Unset):
        probed_mcp_available (bool | None | Unset):
        probed_utc (datetime.datetime | None | Unset):
        effective_tools_available (bool | None | Unset):
        effective_mcp_available (bool | None | Unset):
    """

    tools_available: bool | None | Unset = UNSET
    mcp_available: bool | None | Unset = UNSET
    probed_tools_available: bool | None | Unset = UNSET
    probed_mcp_available: bool | None | Unset = UNSET
    probed_utc: datetime.datetime | None | Unset = UNSET
    effective_tools_available: bool | None | Unset = UNSET
    effective_mcp_available: bool | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        tools_available: bool | None | Unset
        if isinstance(self.tools_available, Unset):
            tools_available = UNSET
        else:
            tools_available = self.tools_available

        mcp_available: bool | None | Unset
        if isinstance(self.mcp_available, Unset):
            mcp_available = UNSET
        else:
            mcp_available = self.mcp_available

        probed_tools_available: bool | None | Unset
        if isinstance(self.probed_tools_available, Unset):
            probed_tools_available = UNSET
        else:
            probed_tools_available = self.probed_tools_available

        probed_mcp_available: bool | None | Unset
        if isinstance(self.probed_mcp_available, Unset):
            probed_mcp_available = UNSET
        else:
            probed_mcp_available = self.probed_mcp_available

        probed_utc: None | str | Unset
        if isinstance(self.probed_utc, Unset):
            probed_utc = UNSET
        elif isinstance(self.probed_utc, datetime.datetime):
            probed_utc = utc_text(self.probed_utc)
        else:
            probed_utc = self.probed_utc

        effective_tools_available: bool | None | Unset
        if isinstance(self.effective_tools_available, Unset):
            effective_tools_available = UNSET
        else:
            effective_tools_available = self.effective_tools_available

        effective_mcp_available: bool | None | Unset
        if isinstance(self.effective_mcp_available, Unset):
            effective_mcp_available = UNSET
        else:
            effective_mcp_available = self.effective_mcp_available

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if tools_available is not UNSET:
            field_dict["ToolsAvailable"] = tools_available
        if mcp_available is not UNSET:
            field_dict["McpAvailable"] = mcp_available
        if probed_tools_available is not UNSET:
            field_dict["ProbedToolsAvailable"] = probed_tools_available
        if probed_mcp_available is not UNSET:
            field_dict["ProbedMcpAvailable"] = probed_mcp_available
        if probed_utc is not UNSET:
            field_dict["ProbedUtc"] = probed_utc
        if effective_tools_available is not UNSET:
            field_dict["EffectiveToolsAvailable"] = effective_tools_available
        if effective_mcp_available is not UNSET:
            field_dict["EffectiveMcpAvailable"] = effective_mcp_available

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_tools_available(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        tools_available = _parse_tools_available(d.pop("ToolsAvailable", UNSET))

        def _parse_mcp_available(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        mcp_available = _parse_mcp_available(d.pop("McpAvailable", UNSET))

        def _parse_probed_tools_available(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        probed_tools_available = _parse_probed_tools_available(d.pop("ProbedToolsAvailable", UNSET))

        def _parse_probed_mcp_available(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        probed_mcp_available = _parse_probed_mcp_available(d.pop("ProbedMcpAvailable", UNSET))

        def _parse_probed_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                probed_utc_type_0 = datetime.datetime.fromisoformat(data)

                return probed_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        probed_utc = _parse_probed_utc(d.pop("ProbedUtc", UNSET))

        def _parse_effective_tools_available(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        effective_tools_available = _parse_effective_tools_available(d.pop("EffectiveToolsAvailable", UNSET))

        def _parse_effective_mcp_available(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        effective_mcp_available = _parse_effective_mcp_available(d.pop("EffectiveMcpAvailable", UNSET))

        model_profile_capabilities = cls(
            tools_available=tools_available,
            mcp_available=mcp_available,
            probed_tools_available=probed_tools_available,
            probed_mcp_available=probed_mcp_available,
            probed_utc=probed_utc,
            effective_tools_available=effective_tools_available,
            effective_mcp_available=effective_mcp_available,
        )

        model_profile_capabilities.additional_properties = d
        return model_profile_capabilities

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
