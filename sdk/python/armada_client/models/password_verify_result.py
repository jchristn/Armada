from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.tenant_state_enum import TenantStateEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="PasswordVerifyResult")

_WIRE_NAMES = camel_names(
    "Valid",
    "IsTenantAdmin",
    "UserId",
    "Email",
    "FirstName",
    "LastName",
    "TenantState",
    "TenantActive",
)


@_attrs_define
class PasswordVerifyResult:
    """
    Attributes:
        valid (bool):
        is_tenant_admin (bool):
        user_id (None | str | Unset):
        email (None | str | Unset):
        first_name (None | str | Unset):
        last_name (None | str | Unset):
        tenant_state (None | TenantStateEnum | Unset):
        tenant_active (bool | None | Unset):
    """

    valid: bool
    is_tenant_admin: bool
    user_id: None | str | Unset = UNSET
    email: None | str | Unset = UNSET
    first_name: None | str | Unset = UNSET
    last_name: None | str | Unset = UNSET
    tenant_state: None | TenantStateEnum | Unset = UNSET
    tenant_active: bool | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        valid = self.valid

        is_tenant_admin = self.is_tenant_admin

        user_id: None | str | Unset
        if isinstance(self.user_id, Unset):
            user_id = UNSET
        else:
            user_id = self.user_id

        email: None | str | Unset
        if isinstance(self.email, Unset):
            email = UNSET
        else:
            email = self.email

        first_name: None | str | Unset
        if isinstance(self.first_name, Unset):
            first_name = UNSET
        else:
            first_name = self.first_name

        last_name: None | str | Unset
        if isinstance(self.last_name, Unset):
            last_name = UNSET
        else:
            last_name = self.last_name

        tenant_state: None | str | Unset
        if isinstance(self.tenant_state, Unset):
            tenant_state = UNSET
        elif isinstance(self.tenant_state, TenantStateEnum):
            tenant_state = self.tenant_state.value
        else:
            tenant_state = self.tenant_state

        tenant_active: bool | None | Unset
        if isinstance(self.tenant_active, Unset):
            tenant_active = UNSET
        else:
            tenant_active = self.tenant_active

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Valid": valid,
                "IsTenantAdmin": is_tenant_admin,
            }
        )
        if user_id is not UNSET:
            field_dict["UserId"] = user_id
        if email is not UNSET:
            field_dict["Email"] = email
        if first_name is not UNSET:
            field_dict["FirstName"] = first_name
        if last_name is not UNSET:
            field_dict["LastName"] = last_name
        if tenant_state is not UNSET:
            field_dict["TenantState"] = tenant_state
        if tenant_active is not UNSET:
            field_dict["TenantActive"] = tenant_active

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        valid = d.pop("Valid")

        is_tenant_admin = d.pop("IsTenantAdmin")

        def _parse_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        user_id = _parse_user_id(d.pop("UserId", UNSET))

        def _parse_email(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        email = _parse_email(d.pop("Email", UNSET))

        def _parse_first_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        first_name = _parse_first_name(d.pop("FirstName", UNSET))

        def _parse_last_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        last_name = _parse_last_name(d.pop("LastName", UNSET))

        def _parse_tenant_state(data: object) -> None | TenantStateEnum | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                tenant_state_type_0 = TenantStateEnum(data)

                return tenant_state_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | TenantStateEnum | Unset, data)

        tenant_state = _parse_tenant_state(d.pop("TenantState", UNSET))

        def _parse_tenant_active(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        tenant_active = _parse_tenant_active(d.pop("TenantActive", UNSET))

        password_verify_result = cls(
            valid=valid,
            is_tenant_admin=is_tenant_admin,
            user_id=user_id,
            email=email,
            first_name=first_name,
            last_name=last_name,
            tenant_state=tenant_state,
            tenant_active=tenant_active,
        )

        password_verify_result.additional_properties = d
        return password_verify_result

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
