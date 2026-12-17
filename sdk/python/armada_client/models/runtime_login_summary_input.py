from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.agent_runtime_enum import AgentRuntimeEnum
from ..models.runtime_login_mode_enum import RuntimeLoginModeEnum
from ..models.runtime_login_status_enum import RuntimeLoginStatusEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="RuntimeLoginSummaryInput")

_WIRE_NAMES = camel_names(
    "Id",
    "Name",
    "Runtime",
    "HarborId",
    "HostName",
    "Mode",
    "AccountEmail",
    "Status",
    "Active",
)


@_attrs_define
class RuntimeLoginSummaryInput:
    """
    Attributes:
        id (str | Unset):
        name (str | Unset):
        runtime (AgentRuntimeEnum | Unset):
        harbor_id (None | str | Unset):
        host_name (str | Unset):
        mode (RuntimeLoginModeEnum | Unset):
        account_email (None | str | Unset):
        status (RuntimeLoginStatusEnum | Unset):
        active (bool | Unset):
    """

    id: str | Unset = UNSET
    name: str | Unset = UNSET
    runtime: AgentRuntimeEnum | Unset = UNSET
    harbor_id: None | str | Unset = UNSET
    host_name: str | Unset = UNSET
    mode: RuntimeLoginModeEnum | Unset = UNSET
    account_email: None | str | Unset = UNSET
    status: RuntimeLoginStatusEnum | Unset = UNSET
    active: bool | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        name = self.name

        runtime: str | Unset = UNSET
        if not isinstance(self.runtime, Unset):
            runtime = self.runtime.value

        harbor_id: None | str | Unset
        if isinstance(self.harbor_id, Unset):
            harbor_id = UNSET
        else:
            harbor_id = self.harbor_id

        host_name = self.host_name

        mode: str | Unset = UNSET
        if not isinstance(self.mode, Unset):
            mode = self.mode.value

        account_email: None | str | Unset
        if isinstance(self.account_email, Unset):
            account_email = UNSET
        else:
            account_email = self.account_email

        status: str | Unset = UNSET
        if not isinstance(self.status, Unset):
            status = self.status.value

        active = self.active

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if id is not UNSET:
            field_dict["Id"] = id
        if name is not UNSET:
            field_dict["Name"] = name
        if runtime is not UNSET:
            field_dict["Runtime"] = runtime
        if harbor_id is not UNSET:
            field_dict["HarborId"] = harbor_id
        if host_name is not UNSET:
            field_dict["HostName"] = host_name
        if mode is not UNSET:
            field_dict["Mode"] = mode
        if account_email is not UNSET:
            field_dict["AccountEmail"] = account_email
        if status is not UNSET:
            field_dict["Status"] = status
        if active is not UNSET:
            field_dict["Active"] = active

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id", UNSET)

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

        host_name = d.pop("HostName", UNSET)

        _mode = d.pop("Mode", UNSET)
        mode: RuntimeLoginModeEnum | Unset
        if isinstance(_mode, Unset):
            mode = UNSET
        else:
            mode = RuntimeLoginModeEnum(_mode)

        def _parse_account_email(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        account_email = _parse_account_email(d.pop("AccountEmail", UNSET))

        _status = d.pop("Status", UNSET)
        status: RuntimeLoginStatusEnum | Unset
        if isinstance(_status, Unset):
            status = UNSET
        else:
            status = RuntimeLoginStatusEnum(_status)

        active = d.pop("Active", UNSET)

        runtime_login_summary_input = cls(
            id=id,
            name=name,
            runtime=runtime,
            harbor_id=harbor_id,
            host_name=host_name,
            mode=mode,
            account_email=account_email,
            status=status,
            active=active,
        )

        runtime_login_summary_input.additional_properties = d
        return runtime_login_summary_input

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
