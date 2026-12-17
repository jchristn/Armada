from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.agent_runtime_enum import AgentRuntimeEnum
from ..models.runtime_login_mode_enum import RuntimeLoginModeEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="RuntimeLoginRequest")

_WIRE_NAMES = camel_names(
    "Name",
    "Runtime",
    "HarborId",
    "Mode",
    "ConfigDirectory",
    "apiKey",
    "MaxConcurrentMissions",
    "Notes",
    "Active",
)


@_attrs_define
class RuntimeLoginRequest:
    """
    Attributes:
        name (None | str | Unset):
        runtime (AgentRuntimeEnum | None | Unset):
        harbor_id (None | str | Unset):
        mode (None | RuntimeLoginModeEnum | Unset):
        config_directory (None | str | Unset):
        api_key (None | str | Unset):
        max_concurrent_missions (int | None | Unset):
        notes (None | str | Unset):
        active (bool | None | Unset):
    """

    name: None | str | Unset = UNSET
    runtime: AgentRuntimeEnum | None | Unset = UNSET
    harbor_id: None | str | Unset = UNSET
    mode: None | RuntimeLoginModeEnum | Unset = UNSET
    config_directory: None | str | Unset = UNSET
    api_key: None | str | Unset = UNSET
    max_concurrent_missions: int | None | Unset = UNSET
    notes: None | str | Unset = UNSET
    active: bool | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        name: None | str | Unset
        if isinstance(self.name, Unset):
            name = UNSET
        else:
            name = self.name

        runtime: None | str | Unset
        if isinstance(self.runtime, Unset):
            runtime = UNSET
        elif isinstance(self.runtime, AgentRuntimeEnum):
            runtime = self.runtime.value
        else:
            runtime = self.runtime

        harbor_id: None | str | Unset
        if isinstance(self.harbor_id, Unset):
            harbor_id = UNSET
        else:
            harbor_id = self.harbor_id

        mode: None | str | Unset
        if isinstance(self.mode, Unset):
            mode = UNSET
        elif isinstance(self.mode, RuntimeLoginModeEnum):
            mode = self.mode.value
        else:
            mode = self.mode

        config_directory: None | str | Unset
        if isinstance(self.config_directory, Unset):
            config_directory = UNSET
        else:
            config_directory = self.config_directory

        api_key: None | str | Unset
        if isinstance(self.api_key, Unset):
            api_key = UNSET
        else:
            api_key = self.api_key

        max_concurrent_missions: int | None | Unset
        if isinstance(self.max_concurrent_missions, Unset):
            max_concurrent_missions = UNSET
        else:
            max_concurrent_missions = self.max_concurrent_missions

        notes: None | str | Unset
        if isinstance(self.notes, Unset):
            notes = UNSET
        else:
            notes = self.notes

        active: bool | None | Unset
        if isinstance(self.active, Unset):
            active = UNSET
        else:
            active = self.active

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if name is not UNSET:
            field_dict["Name"] = name
        if runtime is not UNSET:
            field_dict["Runtime"] = runtime
        if harbor_id is not UNSET:
            field_dict["HarborId"] = harbor_id
        if mode is not UNSET:
            field_dict["Mode"] = mode
        if config_directory is not UNSET:
            field_dict["ConfigDirectory"] = config_directory
        if api_key is not UNSET:
            field_dict["apiKey"] = api_key
        if max_concurrent_missions is not UNSET:
            field_dict["MaxConcurrentMissions"] = max_concurrent_missions
        if notes is not UNSET:
            field_dict["Notes"] = notes
        if active is not UNSET:
            field_dict["Active"] = active

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        name = _parse_name(d.pop("Name", UNSET))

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

        def _parse_harbor_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        harbor_id = _parse_harbor_id(d.pop("HarborId", UNSET))

        def _parse_mode(data: object) -> None | RuntimeLoginModeEnum | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                mode_type_0 = RuntimeLoginModeEnum(data)

                return mode_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | RuntimeLoginModeEnum | Unset, data)

        mode = _parse_mode(d.pop("Mode", UNSET))

        def _parse_config_directory(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        config_directory = _parse_config_directory(d.pop("ConfigDirectory", UNSET))

        def _parse_api_key(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        api_key = _parse_api_key(d.pop("apiKey", UNSET))

        def _parse_max_concurrent_missions(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_concurrent_missions = _parse_max_concurrent_missions(d.pop("MaxConcurrentMissions", UNSET))

        def _parse_notes(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        notes = _parse_notes(d.pop("Notes", UNSET))

        def _parse_active(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        active = _parse_active(d.pop("Active", UNSET))

        runtime_login_request = cls(
            name=name,
            runtime=runtime,
            harbor_id=harbor_id,
            mode=mode,
            config_directory=config_directory,
            api_key=api_key,
            max_concurrent_missions=max_concurrent_missions,
            notes=notes,
            active=active,
        )

        runtime_login_request.additional_properties = d
        return runtime_login_request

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
