from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.tenant_state_enum import TenantStateEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.tenant_create_credential import TenantCreateCredential


T = TypeVar("T", bound="TenantCreateResult")

_WIRE_NAMES = camel_names(
    "Id",
    "Name",
    "Active",
    "IsProtected",
    "State",
    "CreatedUtc",
    "LastUpdateUtc",
    "AdminEmail",
    "AdminPassword",
    "OwnerUserId",
    "OwnerEmail",
    "Credential",
    "StateReason",
    "StateChangedUtc",
    "DeletionScheduledUtc",
    "TimeZone",
)


@_attrs_define
class TenantCreateResult:
    """
    Attributes:
        id (str):
        name (str):
        active (bool):
        is_protected (bool):
        state (TenantStateEnum):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        admin_email (None | str | Unset):
        admin_password (None | str | Unset):
        owner_user_id (None | str | Unset):
        owner_email (None | str | Unset):
        credential (None | TenantCreateCredential | Unset):
        state_reason (None | str | Unset):
        state_changed_utc (datetime.datetime | None | Unset):
        deletion_scheduled_utc (datetime.datetime | None | Unset):
        time_zone (None | str | Unset):
    """

    id: str
    name: str
    active: bool
    is_protected: bool
    state: TenantStateEnum
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    admin_email: None | str | Unset = UNSET
    admin_password: None | str | Unset = UNSET
    owner_user_id: None | str | Unset = UNSET
    owner_email: None | str | Unset = UNSET
    credential: None | TenantCreateCredential | Unset = UNSET
    state_reason: None | str | Unset = UNSET
    state_changed_utc: datetime.datetime | None | Unset = UNSET
    deletion_scheduled_utc: datetime.datetime | None | Unset = UNSET
    time_zone: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.tenant_create_credential import TenantCreateCredential  # noqa: PLC0415

        id = self.id

        name = self.name

        active = self.active

        is_protected = self.is_protected

        state = self.state.value

        created_utc = utc_text(self.created_utc)

        last_update_utc = utc_text(self.last_update_utc)

        admin_email: None | str | Unset
        if isinstance(self.admin_email, Unset):
            admin_email = UNSET
        else:
            admin_email = self.admin_email

        admin_password: None | str | Unset
        if isinstance(self.admin_password, Unset):
            admin_password = UNSET
        else:
            admin_password = self.admin_password

        owner_user_id: None | str | Unset
        if isinstance(self.owner_user_id, Unset):
            owner_user_id = UNSET
        else:
            owner_user_id = self.owner_user_id

        owner_email: None | str | Unset
        if isinstance(self.owner_email, Unset):
            owner_email = UNSET
        else:
            owner_email = self.owner_email

        credential: dict[str, Any] | None | Unset
        if isinstance(self.credential, Unset):
            credential = UNSET
        elif isinstance(self.credential, TenantCreateCredential):
            credential = self.credential.to_dict()
        else:
            credential = self.credential

        state_reason: None | str | Unset
        if isinstance(self.state_reason, Unset):
            state_reason = UNSET
        else:
            state_reason = self.state_reason

        state_changed_utc: None | str | Unset
        if isinstance(self.state_changed_utc, Unset):
            state_changed_utc = UNSET
        elif isinstance(self.state_changed_utc, datetime.datetime):
            state_changed_utc = utc_text(self.state_changed_utc)
        else:
            state_changed_utc = self.state_changed_utc

        deletion_scheduled_utc: None | str | Unset
        if isinstance(self.deletion_scheduled_utc, Unset):
            deletion_scheduled_utc = UNSET
        elif isinstance(self.deletion_scheduled_utc, datetime.datetime):
            deletion_scheduled_utc = utc_text(self.deletion_scheduled_utc)
        else:
            deletion_scheduled_utc = self.deletion_scheduled_utc

        time_zone: None | str | Unset
        if isinstance(self.time_zone, Unset):
            time_zone = UNSET
        else:
            time_zone = self.time_zone

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "Name": name,
                "Active": active,
                "IsProtected": is_protected,
                "State": state,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if admin_email is not UNSET:
            field_dict["AdminEmail"] = admin_email
        if admin_password is not UNSET:
            field_dict["AdminPassword"] = admin_password
        if owner_user_id is not UNSET:
            field_dict["OwnerUserId"] = owner_user_id
        if owner_email is not UNSET:
            field_dict["OwnerEmail"] = owner_email
        if credential is not UNSET:
            field_dict["Credential"] = credential
        if state_reason is not UNSET:
            field_dict["StateReason"] = state_reason
        if state_changed_utc is not UNSET:
            field_dict["StateChangedUtc"] = state_changed_utc
        if deletion_scheduled_utc is not UNSET:
            field_dict["DeletionScheduledUtc"] = deletion_scheduled_utc
        if time_zone is not UNSET:
            field_dict["TimeZone"] = time_zone

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.tenant_create_credential import TenantCreateCredential  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        name = d.pop("Name")

        active = d.pop("Active")

        is_protected = d.pop("IsProtected")

        state = TenantStateEnum(d.pop("State"))

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

        def _parse_admin_email(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        admin_email = _parse_admin_email(d.pop("AdminEmail", UNSET))

        def _parse_admin_password(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        admin_password = _parse_admin_password(d.pop("AdminPassword", UNSET))

        def _parse_owner_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        owner_user_id = _parse_owner_user_id(d.pop("OwnerUserId", UNSET))

        def _parse_owner_email(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        owner_email = _parse_owner_email(d.pop("OwnerEmail", UNSET))

        def _parse_credential(data: object) -> None | TenantCreateCredential | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                credential_type_0 = TenantCreateCredential.from_dict(data)

                return credential_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | TenantCreateCredential | Unset, data)

        credential = _parse_credential(d.pop("Credential", UNSET))

        def _parse_state_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        state_reason = _parse_state_reason(d.pop("StateReason", UNSET))

        def _parse_state_changed_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                state_changed_utc_type_0 = datetime.datetime.fromisoformat(data)

                return state_changed_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        state_changed_utc = _parse_state_changed_utc(d.pop("StateChangedUtc", UNSET))

        def _parse_deletion_scheduled_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                deletion_scheduled_utc_type_0 = datetime.datetime.fromisoformat(data)

                return deletion_scheduled_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        deletion_scheduled_utc = _parse_deletion_scheduled_utc(d.pop("DeletionScheduledUtc", UNSET))

        def _parse_time_zone(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        time_zone = _parse_time_zone(d.pop("TimeZone", UNSET))

        tenant_create_result = cls(
            id=id,
            name=name,
            active=active,
            is_protected=is_protected,
            state=state,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            admin_email=admin_email,
            admin_password=admin_password,
            owner_user_id=owner_user_id,
            owner_email=owner_email,
            credential=credential,
            state_reason=state_reason,
            state_changed_utc=state_changed_utc,
            deletion_scheduled_utc=deletion_scheduled_utc,
            time_zone=time_zone,
        )

        tenant_create_result.additional_properties = d
        return tenant_create_result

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
