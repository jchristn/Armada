from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.agent_runtime_enum import AgentRuntimeEnum
from ..models.runtime_login_mode_enum import RuntimeLoginModeEnum
from ..models.runtime_login_status_enum import RuntimeLoginStatusEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="RuntimeLoginCandidate")

_WIRE_NAMES = camel_names(
    "Runtime",
    "Mode",
    "Status",
    "ProbedUtc",
    "HarborId",
    "ConfigDirectory",
    "AccountEmail",
    "AccountPlan",
)


@_attrs_define
class RuntimeLoginCandidate:
    """
    Attributes:
        runtime (AgentRuntimeEnum):
        mode (RuntimeLoginModeEnum):
        status (RuntimeLoginStatusEnum):
        probed_utc (datetime.datetime):
        harbor_id (None | str | Unset):
        config_directory (None | str | Unset):
        account_email (None | str | Unset):
        account_plan (None | str | Unset):
    """

    runtime: AgentRuntimeEnum
    mode: RuntimeLoginModeEnum
    status: RuntimeLoginStatusEnum
    probed_utc: datetime.datetime
    harbor_id: None | str | Unset = UNSET
    config_directory: None | str | Unset = UNSET
    account_email: None | str | Unset = UNSET
    account_plan: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        runtime = self.runtime.value

        mode = self.mode.value

        status = self.status.value

        probed_utc = utc_text(self.probed_utc)

        harbor_id: None | str | Unset
        if isinstance(self.harbor_id, Unset):
            harbor_id = UNSET
        else:
            harbor_id = self.harbor_id

        config_directory: None | str | Unset
        if isinstance(self.config_directory, Unset):
            config_directory = UNSET
        else:
            config_directory = self.config_directory

        account_email: None | str | Unset
        if isinstance(self.account_email, Unset):
            account_email = UNSET
        else:
            account_email = self.account_email

        account_plan: None | str | Unset
        if isinstance(self.account_plan, Unset):
            account_plan = UNSET
        else:
            account_plan = self.account_plan

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Runtime": runtime,
                "Mode": mode,
                "Status": status,
                "ProbedUtc": probed_utc,
            }
        )
        if harbor_id is not UNSET:
            field_dict["HarborId"] = harbor_id
        if config_directory is not UNSET:
            field_dict["ConfigDirectory"] = config_directory
        if account_email is not UNSET:
            field_dict["AccountEmail"] = account_email
        if account_plan is not UNSET:
            field_dict["AccountPlan"] = account_plan

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        runtime = AgentRuntimeEnum(d.pop("Runtime"))

        mode = RuntimeLoginModeEnum(d.pop("Mode"))

        status = RuntimeLoginStatusEnum(d.pop("Status"))

        probed_utc = datetime.datetime.fromisoformat(d.pop("ProbedUtc"))

        def _parse_harbor_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        harbor_id = _parse_harbor_id(d.pop("HarborId", UNSET))

        def _parse_config_directory(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        config_directory = _parse_config_directory(d.pop("ConfigDirectory", UNSET))

        def _parse_account_email(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        account_email = _parse_account_email(d.pop("AccountEmail", UNSET))

        def _parse_account_plan(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        account_plan = _parse_account_plan(d.pop("AccountPlan", UNSET))

        runtime_login_candidate = cls(
            runtime=runtime,
            mode=mode,
            status=status,
            probed_utc=probed_utc,
            harbor_id=harbor_id,
            config_directory=config_directory,
            account_email=account_email,
            account_plan=account_plan,
        )

        runtime_login_candidate.additional_properties = d
        return runtime_login_candidate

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
