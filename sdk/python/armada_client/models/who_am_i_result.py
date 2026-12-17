from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.tenant_metadata import TenantMetadata
    from ..models.user_master import UserMaster


T = TypeVar("T", bound="WhoAmIResult")

_WIRE_NAMES = camel_names(
    "PasswordChangeRequired",
    "DefaultCredentialsInUse",
    "Tenant",
    "User",
)


@_attrs_define
class WhoAmIResult:
    """
    Attributes:
        password_change_required (bool):
        default_credentials_in_use (bool):
        tenant (None | TenantMetadata | Unset):
        user (None | Unset | UserMaster):
    """

    password_change_required: bool
    default_credentials_in_use: bool
    tenant: None | TenantMetadata | Unset = UNSET
    user: None | Unset | UserMaster = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.tenant_metadata import TenantMetadata  # noqa: PLC0415
        from ..models.user_master import UserMaster  # noqa: PLC0415

        password_change_required = self.password_change_required

        default_credentials_in_use = self.default_credentials_in_use

        tenant: dict[str, Any] | None | Unset
        if isinstance(self.tenant, Unset):
            tenant = UNSET
        elif isinstance(self.tenant, TenantMetadata):
            tenant = self.tenant.to_dict()
        else:
            tenant = self.tenant

        user: dict[str, Any] | None | Unset
        if isinstance(self.user, Unset):
            user = UNSET
        elif isinstance(self.user, UserMaster):
            user = self.user.to_dict()
        else:
            user = self.user

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "PasswordChangeRequired": password_change_required,
                "DefaultCredentialsInUse": default_credentials_in_use,
            }
        )
        if tenant is not UNSET:
            field_dict["Tenant"] = tenant
        if user is not UNSET:
            field_dict["User"] = user

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.tenant_metadata import TenantMetadata  # noqa: PLC0415
        from ..models.user_master import UserMaster  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        password_change_required = d.pop("PasswordChangeRequired")

        default_credentials_in_use = d.pop("DefaultCredentialsInUse")

        def _parse_tenant(data: object) -> None | TenantMetadata | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                tenant_type_0 = TenantMetadata.from_dict(data)

                return tenant_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | TenantMetadata | Unset, data)

        tenant = _parse_tenant(d.pop("Tenant", UNSET))

        def _parse_user(data: object) -> None | Unset | UserMaster:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                user_type_0 = UserMaster.from_dict(data)

                return user_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | Unset | UserMaster, data)

        user = _parse_user(d.pop("User", UNSET))

        who_am_i_result = cls(
            password_change_required=password_change_required,
            default_credentials_in_use=default_credentials_in_use,
            tenant=tenant,
            user=user,
        )

        who_am_i_result.additional_properties = d
        return who_am_i_result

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
