from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.tool_server_effect_class_enum import ToolServerEffectClassEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="EmployeeToolGrant")

_WIRE_NAMES = camel_names(
    "TenantId",
    "EmployeeId",
    "ToolServerId",
    "CreatedUtc",
    "ToolServerName",
    "EffectClass",
    "GrantedByUserId",
)


@_attrs_define
class EmployeeToolGrant:
    """
    Attributes:
        tenant_id (str):
        employee_id (str):
        tool_server_id (str):
        created_utc (datetime.datetime):
        tool_server_name (None | str | Unset):
        effect_class (None | ToolServerEffectClassEnum | Unset):
        granted_by_user_id (None | str | Unset):
    """

    tenant_id: str
    employee_id: str
    tool_server_id: str
    created_utc: datetime.datetime
    tool_server_name: None | str | Unset = UNSET
    effect_class: None | ToolServerEffectClassEnum | Unset = UNSET
    granted_by_user_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        tenant_id = self.tenant_id

        employee_id = self.employee_id

        tool_server_id = self.tool_server_id

        created_utc = utc_text(self.created_utc)

        tool_server_name: None | str | Unset
        if isinstance(self.tool_server_name, Unset):
            tool_server_name = UNSET
        else:
            tool_server_name = self.tool_server_name

        effect_class: None | str | Unset
        if isinstance(self.effect_class, Unset):
            effect_class = UNSET
        elif isinstance(self.effect_class, ToolServerEffectClassEnum):
            effect_class = self.effect_class.value
        else:
            effect_class = self.effect_class

        granted_by_user_id: None | str | Unset
        if isinstance(self.granted_by_user_id, Unset):
            granted_by_user_id = UNSET
        else:
            granted_by_user_id = self.granted_by_user_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "TenantId": tenant_id,
                "EmployeeId": employee_id,
                "ToolServerId": tool_server_id,
                "CreatedUtc": created_utc,
            }
        )
        if tool_server_name is not UNSET:
            field_dict["ToolServerName"] = tool_server_name
        if effect_class is not UNSET:
            field_dict["EffectClass"] = effect_class
        if granted_by_user_id is not UNSET:
            field_dict["GrantedByUserId"] = granted_by_user_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        tenant_id = d.pop("TenantId")

        employee_id = d.pop("EmployeeId")

        tool_server_id = d.pop("ToolServerId")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        def _parse_tool_server_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tool_server_name = _parse_tool_server_name(d.pop("ToolServerName", UNSET))

        def _parse_effect_class(data: object) -> None | ToolServerEffectClassEnum | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                effect_class_type_0 = ToolServerEffectClassEnum(data)

                return effect_class_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | ToolServerEffectClassEnum | Unset, data)

        effect_class = _parse_effect_class(d.pop("EffectClass", UNSET))

        def _parse_granted_by_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        granted_by_user_id = _parse_granted_by_user_id(d.pop("GrantedByUserId", UNSET))

        employee_tool_grant = cls(
            tenant_id=tenant_id,
            employee_id=employee_id,
            tool_server_id=tool_server_id,
            created_utc=created_utc,
            tool_server_name=tool_server_name,
            effect_class=effect_class,
            granted_by_user_id=granted_by_user_id,
        )

        employee_tool_grant.additional_properties = d
        return employee_tool_grant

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
