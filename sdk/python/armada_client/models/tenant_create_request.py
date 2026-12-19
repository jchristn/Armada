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
    from ..models.tenant_owner_request import TenantOwnerRequest


T = TypeVar("T", bound="TenantCreateRequest")

_WIRE_NAMES = camel_names(
    "AdminPassword",
    "Owner",
    "CreateCredential",
    "CredentialName",
    "Id",
    "Name",
    "Active",
    "IsProtected",
    "State",
    "StateReason",
    "StateChangedUtc",
    "DeletionScheduledUtc",
    "TimeZone",
    "CreatedUtc",
    "LastUpdateUtc",
)


@_attrs_define
class TenantCreateRequest:
    """
    Attributes:
        admin_password (None | str | Unset):
        owner (None | TenantOwnerRequest | Unset):
        create_credential (bool | Unset):
        credential_name (None | str | Unset):
        id (str | Unset):
        name (str | Unset):
        active (bool | Unset):
        is_protected (bool | Unset):
        state (TenantStateEnum | Unset):
        state_reason (None | str | Unset):
        state_changed_utc (datetime.datetime | None | Unset):
        deletion_scheduled_utc (datetime.datetime | None | Unset):
        time_zone (None | str | Unset):
        created_utc (datetime.datetime | Unset):
        last_update_utc (datetime.datetime | Unset):
    """

    admin_password: None | str | Unset = UNSET
    owner: None | TenantOwnerRequest | Unset = UNSET
    create_credential: bool | Unset = UNSET
    credential_name: None | str | Unset = UNSET
    id: str | Unset = UNSET
    name: str | Unset = UNSET
    active: bool | Unset = UNSET
    is_protected: bool | Unset = UNSET
    state: TenantStateEnum | Unset = UNSET
    state_reason: None | str | Unset = UNSET
    state_changed_utc: datetime.datetime | None | Unset = UNSET
    deletion_scheduled_utc: datetime.datetime | None | Unset = UNSET
    time_zone: None | str | Unset = UNSET
    created_utc: datetime.datetime | Unset = UNSET
    last_update_utc: datetime.datetime | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.tenant_owner_request import TenantOwnerRequest  # noqa: PLC0415

        admin_password: None | str | Unset
        if isinstance(self.admin_password, Unset):
            admin_password = UNSET
        else:
            admin_password = self.admin_password

        owner: dict[str, Any] | None | Unset
        if isinstance(self.owner, Unset):
            owner = UNSET
        elif isinstance(self.owner, TenantOwnerRequest):
            owner = self.owner.to_dict()
        else:
            owner = self.owner

        create_credential = self.create_credential

        credential_name: None | str | Unset
        if isinstance(self.credential_name, Unset):
            credential_name = UNSET
        else:
            credential_name = self.credential_name

        id = self.id

        name = self.name

        active = self.active

        is_protected = self.is_protected

        state: str | Unset = UNSET
        if not isinstance(self.state, Unset):
            state = self.state.value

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

        created_utc: str | Unset = UNSET
        if not isinstance(self.created_utc, Unset):
            created_utc = utc_text(self.created_utc)

        last_update_utc: str | Unset = UNSET
        if not isinstance(self.last_update_utc, Unset):
            last_update_utc = utc_text(self.last_update_utc)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if admin_password is not UNSET:
            field_dict["AdminPassword"] = admin_password
        if owner is not UNSET:
            field_dict["Owner"] = owner
        if create_credential is not UNSET:
            field_dict["CreateCredential"] = create_credential
        if credential_name is not UNSET:
            field_dict["CredentialName"] = credential_name
        if id is not UNSET:
            field_dict["Id"] = id
        if name is not UNSET:
            field_dict["Name"] = name
        if active is not UNSET:
            field_dict["Active"] = active
        if is_protected is not UNSET:
            field_dict["IsProtected"] = is_protected
        if state is not UNSET:
            field_dict["State"] = state
        if state_reason is not UNSET:
            field_dict["StateReason"] = state_reason
        if state_changed_utc is not UNSET:
            field_dict["StateChangedUtc"] = state_changed_utc
        if deletion_scheduled_utc is not UNSET:
            field_dict["DeletionScheduledUtc"] = deletion_scheduled_utc
        if time_zone is not UNSET:
            field_dict["TimeZone"] = time_zone
        if created_utc is not UNSET:
            field_dict["CreatedUtc"] = created_utc
        if last_update_utc is not UNSET:
            field_dict["LastUpdateUtc"] = last_update_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.tenant_owner_request import TenantOwnerRequest  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_admin_password(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        admin_password = _parse_admin_password(d.pop("AdminPassword", UNSET))

        def _parse_owner(data: object) -> None | TenantOwnerRequest | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                owner_type_0 = TenantOwnerRequest.from_dict(data)

                return owner_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | TenantOwnerRequest | Unset, data)

        owner = _parse_owner(d.pop("Owner", UNSET))

        create_credential = d.pop("CreateCredential", UNSET)

        def _parse_credential_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        credential_name = _parse_credential_name(d.pop("CredentialName", UNSET))

        id = d.pop("Id", UNSET)

        name = d.pop("Name", UNSET)

        active = d.pop("Active", UNSET)

        is_protected = d.pop("IsProtected", UNSET)

        _state = d.pop("State", UNSET)
        state: TenantStateEnum | Unset
        if isinstance(_state, Unset):
            state = UNSET
        else:
            state = TenantStateEnum(_state)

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

        tenant_create_request = cls(
            admin_password=admin_password,
            owner=owner,
            create_credential=create_credential,
            credential_name=credential_name,
            id=id,
            name=name,
            active=active,
            is_protected=is_protected,
            state=state,
            state_reason=state_reason,
            state_changed_utc=state_changed_utc,
            deletion_scheduled_utc=deletion_scheduled_utc,
            time_zone=time_zone,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
        )

        tenant_create_request.additional_properties = d
        return tenant_create_request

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
