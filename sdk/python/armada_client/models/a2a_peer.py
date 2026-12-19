from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.a2a_peer_state_enum import A2APeerStateEnum
from ..models.duty_enum import DutyEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="A2APeer")

_WIRE_NAMES = camel_names(
    "Id",
    "Name",
    "State",
    "Employees",
    "Duties",
    "TasksPerHour",
    "TasksAtOnce",
    "TasksPerDay",
    "SecretId",
    "CreatedUtc",
    "LastUpdateUtc",
    "TenantId",
    "Description",
    "CredentialPreview",
    "CreatedByUserId",
    "LastSeenUtc",
)


@_attrs_define
class A2APeer:
    """
    Attributes:
        id (str):
        name (str):
        state (A2APeerStateEnum):
        employees (list[str]):
        duties (list[DutyEnum]):
        tasks_per_hour (int):
        tasks_at_once (int):
        tasks_per_day (int):
        secret_id (str):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        description (None | str | Unset):
        credential_preview (None | str | Unset):
        created_by_user_id (None | str | Unset):
        last_seen_utc (datetime.datetime | None | Unset):
    """

    id: str
    name: str
    state: A2APeerStateEnum
    employees: list[str]
    duties: list[DutyEnum]
    tasks_per_hour: int
    tasks_at_once: int
    tasks_per_day: int
    secret_id: str
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    description: None | str | Unset = UNSET
    credential_preview: None | str | Unset = UNSET
    created_by_user_id: None | str | Unset = UNSET
    last_seen_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        name = self.name

        state = self.state.value

        employees = self.employees

        duties = []
        for duties_item_data in self.duties:
            duties_item = duties_item_data.value
            duties.append(duties_item)

        tasks_per_hour = self.tasks_per_hour

        tasks_at_once = self.tasks_at_once

        tasks_per_day = self.tasks_per_day

        secret_id = self.secret_id

        created_utc = utc_text(self.created_utc)

        last_update_utc = utc_text(self.last_update_utc)

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        description: None | str | Unset
        if isinstance(self.description, Unset):
            description = UNSET
        else:
            description = self.description

        credential_preview: None | str | Unset
        if isinstance(self.credential_preview, Unset):
            credential_preview = UNSET
        else:
            credential_preview = self.credential_preview

        created_by_user_id: None | str | Unset
        if isinstance(self.created_by_user_id, Unset):
            created_by_user_id = UNSET
        else:
            created_by_user_id = self.created_by_user_id

        last_seen_utc: None | str | Unset
        if isinstance(self.last_seen_utc, Unset):
            last_seen_utc = UNSET
        elif isinstance(self.last_seen_utc, datetime.datetime):
            last_seen_utc = utc_text(self.last_seen_utc)
        else:
            last_seen_utc = self.last_seen_utc

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "Name": name,
                "State": state,
                "Employees": employees,
                "Duties": duties,
                "TasksPerHour": tasks_per_hour,
                "TasksAtOnce": tasks_at_once,
                "TasksPerDay": tasks_per_day,
                "SecretId": secret_id,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if description is not UNSET:
            field_dict["Description"] = description
        if credential_preview is not UNSET:
            field_dict["CredentialPreview"] = credential_preview
        if created_by_user_id is not UNSET:
            field_dict["CreatedByUserId"] = created_by_user_id
        if last_seen_utc is not UNSET:
            field_dict["LastSeenUtc"] = last_seen_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        name = d.pop("Name")

        state = A2APeerStateEnum(d.pop("State"))

        employees = cast(list[str], d.pop("Employees"))

        duties = []
        _duties = d.pop("Duties")
        for duties_item_data in _duties:
            duties_item = DutyEnum(duties_item_data)

            duties.append(duties_item)

        tasks_per_hour = d.pop("TasksPerHour")

        tasks_at_once = d.pop("TasksAtOnce")

        tasks_per_day = d.pop("TasksPerDay")

        secret_id = d.pop("SecretId")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_description(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        description = _parse_description(d.pop("Description", UNSET))

        def _parse_credential_preview(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        credential_preview = _parse_credential_preview(d.pop("CredentialPreview", UNSET))

        def _parse_created_by_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        created_by_user_id = _parse_created_by_user_id(d.pop("CreatedByUserId", UNSET))

        def _parse_last_seen_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                last_seen_utc_type_0 = datetime.datetime.fromisoformat(data)

                return last_seen_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        last_seen_utc = _parse_last_seen_utc(d.pop("LastSeenUtc", UNSET))

        a2a_peer = cls(
            id=id,
            name=name,
            state=state,
            employees=employees,
            duties=duties,
            tasks_per_hour=tasks_per_hour,
            tasks_at_once=tasks_at_once,
            tasks_per_day=tasks_per_day,
            secret_id=secret_id,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            tenant_id=tenant_id,
            description=description,
            credential_preview=credential_preview,
            created_by_user_id=created_by_user_id,
            last_seen_utc=last_seen_utc,
        )

        a2a_peer.additional_properties = d
        return a2a_peer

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
