from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.cli_permission_rule_action_enum import CliPermissionRuleActionEnum
from ..models.cli_permission_rule_scope_enum import CliPermissionRuleScopeEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="CliPermissionRuleInput")

_WIRE_NAMES = camel_names(
    "Id",
    "TenantId",
    "Scope",
    "VesselId",
    "CaptainId",
    "EmployeeId",
    "Pattern",
    "Action",
    "Description",
    "CreatedByUserId",
    "CreatedUtc",
    "LastUpdateUtc",
)


@_attrs_define
class CliPermissionRuleInput:
    """
    Attributes:
        id (str | Unset):
        tenant_id (None | str | Unset):
        scope (CliPermissionRuleScopeEnum | Unset):
        vessel_id (None | str | Unset):
        captain_id (None | str | Unset):
        employee_id (None | str | Unset):
        pattern (str | Unset):
        action (CliPermissionRuleActionEnum | Unset):
        description (None | str | Unset):
        created_by_user_id (None | str | Unset):
        created_utc (datetime.datetime | Unset):
        last_update_utc (datetime.datetime | Unset):
    """

    id: str | Unset = UNSET
    tenant_id: None | str | Unset = UNSET
    scope: CliPermissionRuleScopeEnum | Unset = UNSET
    vessel_id: None | str | Unset = UNSET
    captain_id: None | str | Unset = UNSET
    employee_id: None | str | Unset = UNSET
    pattern: str | Unset = UNSET
    action: CliPermissionRuleActionEnum | Unset = UNSET
    description: None | str | Unset = UNSET
    created_by_user_id: None | str | Unset = UNSET
    created_utc: datetime.datetime | Unset = UNSET
    last_update_utc: datetime.datetime | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        scope: str | Unset = UNSET
        if not isinstance(self.scope, Unset):
            scope = self.scope.value

        vessel_id: None | str | Unset
        if isinstance(self.vessel_id, Unset):
            vessel_id = UNSET
        else:
            vessel_id = self.vessel_id

        captain_id: None | str | Unset
        if isinstance(self.captain_id, Unset):
            captain_id = UNSET
        else:
            captain_id = self.captain_id

        employee_id: None | str | Unset
        if isinstance(self.employee_id, Unset):
            employee_id = UNSET
        else:
            employee_id = self.employee_id

        pattern = self.pattern

        action: str | Unset = UNSET
        if not isinstance(self.action, Unset):
            action = self.action.value

        description: None | str | Unset
        if isinstance(self.description, Unset):
            description = UNSET
        else:
            description = self.description

        created_by_user_id: None | str | Unset
        if isinstance(self.created_by_user_id, Unset):
            created_by_user_id = UNSET
        else:
            created_by_user_id = self.created_by_user_id

        created_utc: str | Unset = UNSET
        if not isinstance(self.created_utc, Unset):
            created_utc = utc_text(self.created_utc)

        last_update_utc: str | Unset = UNSET
        if not isinstance(self.last_update_utc, Unset):
            last_update_utc = utc_text(self.last_update_utc)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if id is not UNSET:
            field_dict["Id"] = id
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if scope is not UNSET:
            field_dict["Scope"] = scope
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if captain_id is not UNSET:
            field_dict["CaptainId"] = captain_id
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if pattern is not UNSET:
            field_dict["Pattern"] = pattern
        if action is not UNSET:
            field_dict["Action"] = action
        if description is not UNSET:
            field_dict["Description"] = description
        if created_by_user_id is not UNSET:
            field_dict["CreatedByUserId"] = created_by_user_id
        if created_utc is not UNSET:
            field_dict["CreatedUtc"] = created_utc
        if last_update_utc is not UNSET:
            field_dict["LastUpdateUtc"] = last_update_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id", UNSET)

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        _scope = d.pop("Scope", UNSET)
        scope: CliPermissionRuleScopeEnum | Unset
        if isinstance(_scope, Unset):
            scope = UNSET
        else:
            scope = CliPermissionRuleScopeEnum(_scope)

        def _parse_vessel_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_id = _parse_vessel_id(d.pop("VesselId", UNSET))

        def _parse_captain_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        captain_id = _parse_captain_id(d.pop("CaptainId", UNSET))

        def _parse_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_id = _parse_employee_id(d.pop("EmployeeId", UNSET))

        pattern = d.pop("Pattern", UNSET)

        _action = d.pop("Action", UNSET)
        action: CliPermissionRuleActionEnum | Unset
        if isinstance(_action, Unset):
            action = UNSET
        else:
            action = CliPermissionRuleActionEnum(_action)

        def _parse_description(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        description = _parse_description(d.pop("Description", UNSET))

        def _parse_created_by_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        created_by_user_id = _parse_created_by_user_id(d.pop("CreatedByUserId", UNSET))

        _created_utc = d.pop("CreatedUtc", UNSET)
        created_utc: datetime.datetime | Unset
        if isinstance(_created_utc, Unset):
            created_utc = UNSET
        else:
            created_utc = datetime.datetime.fromisoformat(_created_utc)

        _last_update_utc = d.pop("LastUpdateUtc", UNSET)
        last_update_utc: datetime.datetime | Unset
        if isinstance(_last_update_utc, Unset):
            last_update_utc = UNSET
        else:
            last_update_utc = datetime.datetime.fromisoformat(_last_update_utc)

        cli_permission_rule_input = cls(
            id=id,
            tenant_id=tenant_id,
            scope=scope,
            vessel_id=vessel_id,
            captain_id=captain_id,
            employee_id=employee_id,
            pattern=pattern,
            action=action,
            description=description,
            created_by_user_id=created_by_user_id,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
        )

        cli_permission_rule_input.additional_properties = d
        return cli_permission_rule_input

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
