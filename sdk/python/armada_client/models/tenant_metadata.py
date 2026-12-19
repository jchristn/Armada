from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.tenant_state_enum import TenantStateEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="TenantMetadata")

_WIRE_NAMES = camel_names(
    "Id",
    "Name",
    "Active",
    "IsProtected",
    "State",
    "CreatedUtc",
    "LastUpdateUtc",
    "StateReason",
    "StateChangedUtc",
    "DeletionScheduledUtc",
    "TimeZone",
)


@_attrs_define
class TenantMetadata:
    """
    Attributes:
        id (str):
        name (str):
        active (bool):
        is_protected (bool):
        state (TenantStateEnum):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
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
    state_reason: None | str | Unset = UNSET
    state_changed_utc: datetime.datetime | None | Unset = UNSET
    deletion_scheduled_utc: datetime.datetime | None | Unset = UNSET
    time_zone: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        name = self.name

        active = self.active

        is_protected = self.is_protected

        state = self.state.value

        created_utc = utc_text(self.created_utc)

        last_update_utc = utc_text(self.last_update_utc)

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
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        name = d.pop("Name")

        active = d.pop("Active")

        is_protected = d.pop("IsProtected")

        state = TenantStateEnum(d.pop("State"))

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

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

        tenant_metadata = cls(
            id=id,
            name=name,
            active=active,
            is_protected=is_protected,
            state=state,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            state_reason=state_reason,
            state_changed_utc=state_changed_utc,
            deletion_scheduled_utc=deletion_scheduled_utc,
            time_zone=time_zone,
        )

        tenant_metadata.additional_properties = d
        return tenant_metadata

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
