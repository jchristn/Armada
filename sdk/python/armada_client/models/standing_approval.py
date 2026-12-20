from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.host_command_act_kind_enum import HostCommandActKindEnum
from ..models.standing_approval_scope_enum import StandingApprovalScopeEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="StandingApproval")

_WIRE_NAMES = camel_names(
    "Id",
    "Scope",
    "Acts",
    "GrantedByServerAdmin",
    "CreatedUtc",
    "UseCount",
    "Active",
    "TenantId",
    "EmployeeId",
    "Reason",
    "GrantedByUserId",
    "RevokedUtc",
    "RevokedByUserId",
    "LastUsedUtc",
)


@_attrs_define
class StandingApproval:
    """
    Attributes:
        id (str):
        scope (StandingApprovalScopeEnum):
        acts (list[HostCommandActKindEnum]):
        granted_by_server_admin (bool):
        created_utc (datetime.datetime):
        use_count (int):
        active (bool):
        tenant_id (None | str | Unset):
        employee_id (None | str | Unset):
        reason (None | str | Unset):
        granted_by_user_id (None | str | Unset):
        revoked_utc (datetime.datetime | None | Unset):
        revoked_by_user_id (None | str | Unset):
        last_used_utc (datetime.datetime | None | Unset):
    """

    id: str
    scope: StandingApprovalScopeEnum
    acts: list[HostCommandActKindEnum]
    granted_by_server_admin: bool
    created_utc: datetime.datetime
    use_count: int
    active: bool
    tenant_id: None | str | Unset = UNSET
    employee_id: None | str | Unset = UNSET
    reason: None | str | Unset = UNSET
    granted_by_user_id: None | str | Unset = UNSET
    revoked_utc: datetime.datetime | None | Unset = UNSET
    revoked_by_user_id: None | str | Unset = UNSET
    last_used_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        scope = self.scope.value

        acts = []
        for acts_item_data in self.acts:
            acts_item = acts_item_data.value
            acts.append(acts_item)

        granted_by_server_admin = self.granted_by_server_admin

        created_utc = utc_text(self.created_utc)

        use_count = self.use_count

        active = self.active

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        employee_id: None | str | Unset
        if isinstance(self.employee_id, Unset):
            employee_id = UNSET
        else:
            employee_id = self.employee_id

        reason: None | str | Unset
        if isinstance(self.reason, Unset):
            reason = UNSET
        else:
            reason = self.reason

        granted_by_user_id: None | str | Unset
        if isinstance(self.granted_by_user_id, Unset):
            granted_by_user_id = UNSET
        else:
            granted_by_user_id = self.granted_by_user_id

        revoked_utc: None | str | Unset
        if isinstance(self.revoked_utc, Unset):
            revoked_utc = UNSET
        elif isinstance(self.revoked_utc, datetime.datetime):
            revoked_utc = utc_text(self.revoked_utc)
        else:
            revoked_utc = self.revoked_utc

        revoked_by_user_id: None | str | Unset
        if isinstance(self.revoked_by_user_id, Unset):
            revoked_by_user_id = UNSET
        else:
            revoked_by_user_id = self.revoked_by_user_id

        last_used_utc: None | str | Unset
        if isinstance(self.last_used_utc, Unset):
            last_used_utc = UNSET
        elif isinstance(self.last_used_utc, datetime.datetime):
            last_used_utc = utc_text(self.last_used_utc)
        else:
            last_used_utc = self.last_used_utc

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "Scope": scope,
                "Acts": acts,
                "GrantedByServerAdmin": granted_by_server_admin,
                "CreatedUtc": created_utc,
                "UseCount": use_count,
                "Active": active,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if reason is not UNSET:
            field_dict["Reason"] = reason
        if granted_by_user_id is not UNSET:
            field_dict["GrantedByUserId"] = granted_by_user_id
        if revoked_utc is not UNSET:
            field_dict["RevokedUtc"] = revoked_utc
        if revoked_by_user_id is not UNSET:
            field_dict["RevokedByUserId"] = revoked_by_user_id
        if last_used_utc is not UNSET:
            field_dict["LastUsedUtc"] = last_used_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        scope = StandingApprovalScopeEnum(d.pop("Scope"))

        acts = []
        _acts = d.pop("Acts")
        for acts_item_data in _acts:
            acts_item = HostCommandActKindEnum(acts_item_data)

            acts.append(acts_item)

        granted_by_server_admin = d.pop("GrantedByServerAdmin")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        use_count = d.pop("UseCount")

        active = d.pop("Active")

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_id = _parse_employee_id(d.pop("EmployeeId", UNSET))

        def _parse_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        reason = _parse_reason(d.pop("Reason", UNSET))

        def _parse_granted_by_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        granted_by_user_id = _parse_granted_by_user_id(d.pop("GrantedByUserId", UNSET))

        def _parse_revoked_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                revoked_utc_type_0 = datetime.datetime.fromisoformat(data)

                return revoked_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        revoked_utc = _parse_revoked_utc(d.pop("RevokedUtc", UNSET))

        def _parse_revoked_by_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        revoked_by_user_id = _parse_revoked_by_user_id(d.pop("RevokedByUserId", UNSET))

        def _parse_last_used_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                last_used_utc_type_0 = datetime.datetime.fromisoformat(data)

                return last_used_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        last_used_utc = _parse_last_used_utc(d.pop("LastUsedUtc", UNSET))

        standing_approval = cls(
            id=id,
            scope=scope,
            acts=acts,
            granted_by_server_admin=granted_by_server_admin,
            created_utc=created_utc,
            use_count=use_count,
            active=active,
            tenant_id=tenant_id,
            employee_id=employee_id,
            reason=reason,
            granted_by_user_id=granted_by_user_id,
            revoked_utc=revoked_utc,
            revoked_by_user_id=revoked_by_user_id,
            last_used_utc=last_used_utc,
        )

        standing_approval.additional_properties = d
        return standing_approval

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
