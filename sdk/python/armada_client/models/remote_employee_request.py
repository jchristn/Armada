from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.duty_enum import DutyEnum
from ..models.remote_protocol_enum import RemoteProtocolEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="RemoteEmployeeRequest")

_WIRE_NAMES = camel_names(
    "Name",
    "Description",
    "Protocol",
    "Endpoint",
    "McpTool",
    "CredentialSecretId",
    "Duties",
    "ParentEmployeeId",
    "Reason",
)


@_attrs_define
class RemoteEmployeeRequest:
    """
    Attributes:
        name (None | str | Unset):
        description (None | str | Unset):
        protocol (RemoteProtocolEnum | Unset):
        endpoint (None | str | Unset):
        mcp_tool (None | str | Unset):
        credential_secret_id (None | str | Unset):
        duties (list[DutyEnum] | None | Unset):
        parent_employee_id (None | str | Unset):
        reason (None | str | Unset):
    """

    name: None | str | Unset = UNSET
    description: None | str | Unset = UNSET
    protocol: RemoteProtocolEnum | Unset = UNSET
    endpoint: None | str | Unset = UNSET
    mcp_tool: None | str | Unset = UNSET
    credential_secret_id: None | str | Unset = UNSET
    duties: list[DutyEnum] | None | Unset = UNSET
    parent_employee_id: None | str | Unset = UNSET
    reason: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        name: None | str | Unset
        if isinstance(self.name, Unset):
            name = UNSET
        else:
            name = self.name

        description: None | str | Unset
        if isinstance(self.description, Unset):
            description = UNSET
        else:
            description = self.description

        protocol: str | Unset = UNSET
        if not isinstance(self.protocol, Unset):
            protocol = self.protocol.value

        endpoint: None | str | Unset
        if isinstance(self.endpoint, Unset):
            endpoint = UNSET
        else:
            endpoint = self.endpoint

        mcp_tool: None | str | Unset
        if isinstance(self.mcp_tool, Unset):
            mcp_tool = UNSET
        else:
            mcp_tool = self.mcp_tool

        credential_secret_id: None | str | Unset
        if isinstance(self.credential_secret_id, Unset):
            credential_secret_id = UNSET
        else:
            credential_secret_id = self.credential_secret_id

        duties: list[str] | None | Unset
        if isinstance(self.duties, Unset):
            duties = UNSET
        elif isinstance(self.duties, list):
            duties = []
            for duties_type_0_item_data in self.duties:
                duties_type_0_item = duties_type_0_item_data.value
                duties.append(duties_type_0_item)

        else:
            duties = self.duties

        parent_employee_id: None | str | Unset
        if isinstance(self.parent_employee_id, Unset):
            parent_employee_id = UNSET
        else:
            parent_employee_id = self.parent_employee_id

        reason: None | str | Unset
        if isinstance(self.reason, Unset):
            reason = UNSET
        else:
            reason = self.reason

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if name is not UNSET:
            field_dict["Name"] = name
        if description is not UNSET:
            field_dict["Description"] = description
        if protocol is not UNSET:
            field_dict["Protocol"] = protocol
        if endpoint is not UNSET:
            field_dict["Endpoint"] = endpoint
        if mcp_tool is not UNSET:
            field_dict["McpTool"] = mcp_tool
        if credential_secret_id is not UNSET:
            field_dict["CredentialSecretId"] = credential_secret_id
        if duties is not UNSET:
            field_dict["Duties"] = duties
        if parent_employee_id is not UNSET:
            field_dict["ParentEmployeeId"] = parent_employee_id
        if reason is not UNSET:
            field_dict["Reason"] = reason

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

        def _parse_description(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        description = _parse_description(d.pop("Description", UNSET))

        _protocol = d.pop("Protocol", UNSET)
        protocol: RemoteProtocolEnum | Unset
        if isinstance(_protocol, Unset):
            protocol = UNSET
        else:
            protocol = RemoteProtocolEnum(_protocol)

        def _parse_endpoint(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        endpoint = _parse_endpoint(d.pop("Endpoint", UNSET))

        def _parse_mcp_tool(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        mcp_tool = _parse_mcp_tool(d.pop("McpTool", UNSET))

        def _parse_credential_secret_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        credential_secret_id = _parse_credential_secret_id(d.pop("CredentialSecretId", UNSET))

        def _parse_duties(data: object) -> list[DutyEnum] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                duties_type_0 = []
                _duties_type_0 = data
                for duties_type_0_item_data in _duties_type_0:
                    duties_type_0_item = DutyEnum(duties_type_0_item_data)

                    duties_type_0.append(duties_type_0_item)

                return duties_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[DutyEnum] | None | Unset, data)

        duties = _parse_duties(d.pop("Duties", UNSET))

        def _parse_parent_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        parent_employee_id = _parse_parent_employee_id(d.pop("ParentEmployeeId", UNSET))

        def _parse_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        reason = _parse_reason(d.pop("Reason", UNSET))

        remote_employee_request = cls(
            name=name,
            description=description,
            protocol=protocol,
            endpoint=endpoint,
            mcp_tool=mcp_tool,
            credential_secret_id=credential_secret_id,
            duties=duties,
            parent_employee_id=parent_employee_id,
            reason=reason,
        )

        remote_employee_request.additional_properties = d
        return remote_employee_request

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
