from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.agent_runtime_enum import AgentRuntimeEnum
from ..models.runtime_login_mode_enum import RuntimeLoginModeEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="RuntimeLoginAdoptRequest")

_WIRE_NAMES = camel_names(
    "Name",
    "Runtime",
    "HarborId",
    "Mode",
    "ConfigDirectory",
)


@_attrs_define
class RuntimeLoginAdoptRequest:
    """
    Attributes:
        name (str | Unset):
        runtime (AgentRuntimeEnum | Unset):
        harbor_id (None | str | Unset):
        mode (RuntimeLoginModeEnum | Unset):
        config_directory (None | str | Unset):
    """

    name: str | Unset = UNSET
    runtime: AgentRuntimeEnum | Unset = UNSET
    harbor_id: None | str | Unset = UNSET
    mode: RuntimeLoginModeEnum | Unset = UNSET
    config_directory: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        name = self.name

        runtime: str | Unset = UNSET
        if not isinstance(self.runtime, Unset):
            runtime = self.runtime.value

        harbor_id: None | str | Unset
        if isinstance(self.harbor_id, Unset):
            harbor_id = UNSET
        else:
            harbor_id = self.harbor_id

        mode: str | Unset = UNSET
        if not isinstance(self.mode, Unset):
            mode = self.mode.value

        config_directory: None | str | Unset
        if isinstance(self.config_directory, Unset):
            config_directory = UNSET
        else:
            config_directory = self.config_directory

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

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        name = d.pop("Name", UNSET)

        _runtime = d.pop("Runtime", UNSET)
        runtime: AgentRuntimeEnum | Unset
        if isinstance(_runtime, Unset):
            runtime = UNSET
        else:
            runtime = AgentRuntimeEnum(_runtime)

        def _parse_harbor_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        harbor_id = _parse_harbor_id(d.pop("HarborId", UNSET))

        _mode = d.pop("Mode", UNSET)
        mode: RuntimeLoginModeEnum | Unset
        if isinstance(_mode, Unset):
            mode = UNSET
        else:
            mode = RuntimeLoginModeEnum(_mode)

        def _parse_config_directory(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        config_directory = _parse_config_directory(d.pop("ConfigDirectory", UNSET))

        runtime_login_adopt_request = cls(
            name=name,
            runtime=runtime,
            harbor_id=harbor_id,
            mode=mode,
            config_directory=config_directory,
        )

        runtime_login_adopt_request.additional_properties = d
        return runtime_login_adopt_request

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
