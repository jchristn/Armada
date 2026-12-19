from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.secret_delivery_mode_enum import SecretDeliveryModeEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.secret_grant_scope_input import SecretGrantScopeInput


T = TypeVar("T", bound="SecretGrantRequest")

_WIRE_NAMES = camel_names(
    "Secret",
    "Employee",
    "ToolServer",
    "WorkflowProfileId",
    "Scopes",
    "DeliveryMode",
    "VariableName",
    "FileName",
    "HarborId",
    "KeyReach",
    "ExpiresUtc",
    "Delegable",
    "SourceGrantId",
)


@_attrs_define
class SecretGrantRequest:
    """
    Attributes:
        secret (str | Unset):
        employee (None | str | Unset):
        tool_server (None | str | Unset):
        workflow_profile_id (None | str | Unset):
        scopes (list[SecretGrantScopeInput] | Unset):
        delivery_mode (SecretDeliveryModeEnum | Unset):
        variable_name (None | str | Unset):
        file_name (None | str | Unset):
        harbor_id (None | str | Unset):
        key_reach (None | str | Unset):
        expires_utc (datetime.datetime | None | Unset):
        delegable (bool | Unset):
        source_grant_id (None | str | Unset):
    """

    secret: str | Unset = UNSET
    employee: None | str | Unset = UNSET
    tool_server: None | str | Unset = UNSET
    workflow_profile_id: None | str | Unset = UNSET
    scopes: list[SecretGrantScopeInput] | Unset = UNSET
    delivery_mode: SecretDeliveryModeEnum | Unset = UNSET
    variable_name: None | str | Unset = UNSET
    file_name: None | str | Unset = UNSET
    harbor_id: None | str | Unset = UNSET
    key_reach: None | str | Unset = UNSET
    expires_utc: datetime.datetime | None | Unset = UNSET
    delegable: bool | Unset = UNSET
    source_grant_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        secret = self.secret

        employee: None | str | Unset
        if isinstance(self.employee, Unset):
            employee = UNSET
        else:
            employee = self.employee

        tool_server: None | str | Unset
        if isinstance(self.tool_server, Unset):
            tool_server = UNSET
        else:
            tool_server = self.tool_server

        workflow_profile_id: None | str | Unset
        if isinstance(self.workflow_profile_id, Unset):
            workflow_profile_id = UNSET
        else:
            workflow_profile_id = self.workflow_profile_id

        scopes: list[dict[str, Any]] | Unset = UNSET
        if not isinstance(self.scopes, Unset):
            scopes = []
            for scopes_item_data in self.scopes:
                scopes_item = scopes_item_data.to_dict()
                scopes.append(scopes_item)

        delivery_mode: str | Unset = UNSET
        if not isinstance(self.delivery_mode, Unset):
            delivery_mode = self.delivery_mode.value

        variable_name: None | str | Unset
        if isinstance(self.variable_name, Unset):
            variable_name = UNSET
        else:
            variable_name = self.variable_name

        file_name: None | str | Unset
        if isinstance(self.file_name, Unset):
            file_name = UNSET
        else:
            file_name = self.file_name

        harbor_id: None | str | Unset
        if isinstance(self.harbor_id, Unset):
            harbor_id = UNSET
        else:
            harbor_id = self.harbor_id

        key_reach: None | str | Unset
        if isinstance(self.key_reach, Unset):
            key_reach = UNSET
        else:
            key_reach = self.key_reach

        expires_utc: None | str | Unset
        if isinstance(self.expires_utc, Unset):
            expires_utc = UNSET
        elif isinstance(self.expires_utc, datetime.datetime):
            expires_utc = utc_text(self.expires_utc)
        else:
            expires_utc = self.expires_utc

        delegable = self.delegable

        source_grant_id: None | str | Unset
        if isinstance(self.source_grant_id, Unset):
            source_grant_id = UNSET
        else:
            source_grant_id = self.source_grant_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if secret is not UNSET:
            field_dict["Secret"] = secret
        if employee is not UNSET:
            field_dict["Employee"] = employee
        if tool_server is not UNSET:
            field_dict["ToolServer"] = tool_server
        if workflow_profile_id is not UNSET:
            field_dict["WorkflowProfileId"] = workflow_profile_id
        if scopes is not UNSET:
            field_dict["Scopes"] = scopes
        if delivery_mode is not UNSET:
            field_dict["DeliveryMode"] = delivery_mode
        if variable_name is not UNSET:
            field_dict["VariableName"] = variable_name
        if file_name is not UNSET:
            field_dict["FileName"] = file_name
        if harbor_id is not UNSET:
            field_dict["HarborId"] = harbor_id
        if key_reach is not UNSET:
            field_dict["KeyReach"] = key_reach
        if expires_utc is not UNSET:
            field_dict["ExpiresUtc"] = expires_utc
        if delegable is not UNSET:
            field_dict["Delegable"] = delegable
        if source_grant_id is not UNSET:
            field_dict["SourceGrantId"] = source_grant_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.secret_grant_scope_input import SecretGrantScopeInput  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        secret = d.pop("Secret", UNSET)

        def _parse_employee(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee = _parse_employee(d.pop("Employee", UNSET))

        def _parse_tool_server(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tool_server = _parse_tool_server(d.pop("ToolServer", UNSET))

        def _parse_workflow_profile_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        workflow_profile_id = _parse_workflow_profile_id(d.pop("WorkflowProfileId", UNSET))

        _scopes = d.pop("Scopes", UNSET)
        scopes: list[SecretGrantScopeInput] | Unset = UNSET
        if _scopes is not UNSET:
            scopes = []
            for scopes_item_data in _scopes:
                scopes_item = SecretGrantScopeInput.from_dict(scopes_item_data)

                scopes.append(scopes_item)

        _delivery_mode = d.pop("DeliveryMode", UNSET)
        delivery_mode: SecretDeliveryModeEnum | Unset
        if isinstance(_delivery_mode, Unset):
            delivery_mode = UNSET
        else:
            delivery_mode = SecretDeliveryModeEnum(_delivery_mode)

        def _parse_variable_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        variable_name = _parse_variable_name(d.pop("VariableName", UNSET))

        def _parse_file_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        file_name = _parse_file_name(d.pop("FileName", UNSET))

        def _parse_harbor_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        harbor_id = _parse_harbor_id(d.pop("HarborId", UNSET))

        def _parse_key_reach(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        key_reach = _parse_key_reach(d.pop("KeyReach", UNSET))

        def _parse_expires_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                expires_utc_type_0 = datetime.datetime.fromisoformat(data)

                return expires_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        expires_utc = _parse_expires_utc(d.pop("ExpiresUtc", UNSET))

        delegable = d.pop("Delegable", UNSET)

        def _parse_source_grant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        source_grant_id = _parse_source_grant_id(d.pop("SourceGrantId", UNSET))

        secret_grant_request = cls(
            secret=secret,
            employee=employee,
            tool_server=tool_server,
            workflow_profile_id=workflow_profile_id,
            scopes=scopes,
            delivery_mode=delivery_mode,
            variable_name=variable_name,
            file_name=file_name,
            harbor_id=harbor_id,
            key_reach=key_reach,
            expires_utc=expires_utc,
            delegable=delegable,
            source_grant_id=source_grant_id,
        )

        secret_grant_request.additional_properties = d
        return secret_grant_request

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
