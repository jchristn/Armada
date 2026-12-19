from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.tenant_state_enum import TenantStateEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="AuthenticateResult")

_WIRE_NAMES = camel_names(
    "Success",
    "PasswordChangeRequired",
    "GeneratedPassword",
    "Token",
    "ExpiresUtc",
    "AccountState",
    "StateReason",
    "PortalUrl",
)


@_attrs_define
class AuthenticateResult:
    """
    Attributes:
        success (bool):
        password_change_required (bool):
        generated_password (bool):
        token (None | str | Unset):
        expires_utc (datetime.datetime | None | Unset):
        account_state (None | TenantStateEnum | Unset):
        state_reason (None | str | Unset):
        portal_url (None | str | Unset):
    """

    success: bool
    password_change_required: bool
    generated_password: bool
    token: None | str | Unset = UNSET
    expires_utc: datetime.datetime | None | Unset = UNSET
    account_state: None | TenantStateEnum | Unset = UNSET
    state_reason: None | str | Unset = UNSET
    portal_url: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        success = self.success

        password_change_required = self.password_change_required

        generated_password = self.generated_password

        token: None | str | Unset
        if isinstance(self.token, Unset):
            token = UNSET
        else:
            token = self.token

        expires_utc: None | str | Unset
        if isinstance(self.expires_utc, Unset):
            expires_utc = UNSET
        elif isinstance(self.expires_utc, datetime.datetime):
            expires_utc = utc_text(self.expires_utc)
        else:
            expires_utc = self.expires_utc

        account_state: None | str | Unset
        if isinstance(self.account_state, Unset):
            account_state = UNSET
        elif isinstance(self.account_state, TenantStateEnum):
            account_state = self.account_state.value
        else:
            account_state = self.account_state

        state_reason: None | str | Unset
        if isinstance(self.state_reason, Unset):
            state_reason = UNSET
        else:
            state_reason = self.state_reason

        portal_url: None | str | Unset
        if isinstance(self.portal_url, Unset):
            portal_url = UNSET
        else:
            portal_url = self.portal_url

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Success": success,
                "PasswordChangeRequired": password_change_required,
                "GeneratedPassword": generated_password,
            }
        )
        if token is not UNSET:
            field_dict["Token"] = token
        if expires_utc is not UNSET:
            field_dict["ExpiresUtc"] = expires_utc
        if account_state is not UNSET:
            field_dict["AccountState"] = account_state
        if state_reason is not UNSET:
            field_dict["StateReason"] = state_reason
        if portal_url is not UNSET:
            field_dict["PortalUrl"] = portal_url

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        success = d.pop("Success")

        password_change_required = d.pop("PasswordChangeRequired")

        generated_password = d.pop("GeneratedPassword")

        def _parse_token(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        token = _parse_token(d.pop("Token", UNSET))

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

        def _parse_account_state(data: object) -> None | TenantStateEnum | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                account_state_type_0 = TenantStateEnum(data)

                return account_state_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | TenantStateEnum | Unset, data)

        account_state = _parse_account_state(d.pop("AccountState", UNSET))

        def _parse_state_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        state_reason = _parse_state_reason(d.pop("StateReason", UNSET))

        def _parse_portal_url(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        portal_url = _parse_portal_url(d.pop("PortalUrl", UNSET))

        authenticate_result = cls(
            success=success,
            password_change_required=password_change_required,
            generated_password=generated_password,
            token=token,
            expires_utc=expires_utc,
            account_state=account_state,
            state_reason=state_reason,
            portal_url=portal_url,
        )

        authenticate_result.additional_properties = d
        return authenticate_result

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
