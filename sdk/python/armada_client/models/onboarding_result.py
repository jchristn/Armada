from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.credential import Credential
    from ..models.tenant_metadata import TenantMetadata
    from ..models.user_master import UserMaster


T = TypeVar("T", bound="OnboardingResult")

_WIRE_NAMES = camel_names(
    "Success",
    "Tenant",
    "User",
    "Credential",
    "ErrorMessage",
)


@_attrs_define
class OnboardingResult:
    """
    Attributes:
        success (bool):
        tenant (None | TenantMetadata | Unset):
        user (None | Unset | UserMaster):
        credential (Credential | None | Unset):
        error_message (None | str | Unset):
    """

    success: bool
    tenant: None | TenantMetadata | Unset = UNSET
    user: None | Unset | UserMaster = UNSET
    credential: Credential | None | Unset = UNSET
    error_message: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.credential import Credential  # noqa: PLC0415
        from ..models.tenant_metadata import TenantMetadata  # noqa: PLC0415
        from ..models.user_master import UserMaster  # noqa: PLC0415

        success = self.success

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

        credential: dict[str, Any] | None | Unset
        if isinstance(self.credential, Unset):
            credential = UNSET
        elif isinstance(self.credential, Credential):
            credential = self.credential.to_dict()
        else:
            credential = self.credential

        error_message: None | str | Unset
        if isinstance(self.error_message, Unset):
            error_message = UNSET
        else:
            error_message = self.error_message

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Success": success,
            }
        )
        if tenant is not UNSET:
            field_dict["Tenant"] = tenant
        if user is not UNSET:
            field_dict["User"] = user
        if credential is not UNSET:
            field_dict["Credential"] = credential
        if error_message is not UNSET:
            field_dict["ErrorMessage"] = error_message

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.credential import Credential  # noqa: PLC0415
        from ..models.tenant_metadata import TenantMetadata  # noqa: PLC0415
        from ..models.user_master import UserMaster  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        success = d.pop("Success")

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

        def _parse_credential(data: object) -> Credential | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                credential_type_0 = Credential.from_dict(data)

                return credential_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(Credential | None | Unset, data)

        credential = _parse_credential(d.pop("Credential", UNSET))

        def _parse_error_message(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        error_message = _parse_error_message(d.pop("ErrorMessage", UNSET))

        onboarding_result = cls(
            success=success,
            tenant=tenant,
            user=user,
            credential=credential,
            error_message=error_message,
        )

        onboarding_result.additional_properties = d
        return onboarding_result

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
