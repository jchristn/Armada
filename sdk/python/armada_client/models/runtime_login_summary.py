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

T = TypeVar("T", bound="RuntimeLoginSummary")

_WIRE_NAMES = camel_names(
    "Id",
    "Name",
    "Runtime",
    "HostName",
    "Mode",
    "Status",
    "Active",
    "HarborId",
    "AccountEmail",
)


@_attrs_define
class RuntimeLoginSummary:
    """
    Attributes:
        id (str):
        name (str):
        runtime (AgentRuntimeEnum):
        host_name (str):
        mode (RuntimeLoginModeEnum):
        status (RuntimeLoginStatusEnum):
        active (bool):
        harbor_id (None | str | Unset):
        account_email (None | str | Unset):
    """

    id: str
    name: str
    runtime: AgentRuntimeEnum
    host_name: str
    mode: RuntimeLoginModeEnum
    status: RuntimeLoginStatusEnum
    active: bool
    harbor_id: None | str | Unset = UNSET
    account_email: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        name = self.name

        runtime = self.runtime.value

        host_name = self.host_name

        mode = self.mode.value

        status = self.status.value

        active = self.active

        harbor_id: None | str | Unset
        if isinstance(self.harbor_id, Unset):
            harbor_id = UNSET
        else:
            harbor_id = self.harbor_id

        account_email: None | str | Unset
        if isinstance(self.account_email, Unset):
            account_email = UNSET
        else:
            account_email = self.account_email

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "Name": name,
                "Runtime": runtime,
                "HostName": host_name,
                "Mode": mode,
                "Status": status,
                "Active": active,
            }
        )
        if harbor_id is not UNSET:
            field_dict["HarborId"] = harbor_id
        if account_email is not UNSET:
            field_dict["AccountEmail"] = account_email

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        name = d.pop("Name")

        runtime = AgentRuntimeEnum(d.pop("Runtime"))

        host_name = d.pop("HostName")

        mode = RuntimeLoginModeEnum(d.pop("Mode"))

        status = RuntimeLoginStatusEnum(d.pop("Status"))

        active = d.pop("Active")

        def _parse_harbor_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        harbor_id = _parse_harbor_id(d.pop("HarborId", UNSET))

        def _parse_account_email(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        account_email = _parse_account_email(d.pop("AccountEmail", UNSET))

        runtime_login_summary = cls(
            id=id,
            name=name,
            runtime=runtime,
            host_name=host_name,
            mode=mode,
            status=status,
            active=active,
            harbor_id=harbor_id,
            account_email=account_email,
        )

        runtime_login_summary.additional_properties = d
        return runtime_login_summary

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
