from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.scratch_workspace_kind_enum import ScratchWorkspaceKindEnum
from ..models.scratch_workspace_status_enum import ScratchWorkspaceStatusEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="ScratchWorkspace")

_WIRE_NAMES = camel_names(
    "Id",
    "TenantId",
    "Kind",
    "Status",
    "MaxBytes",
    "BytesUsed",
    "RetentionDays",
    "CreatedUtc",
    "LastUpdateUtc",
    "UserId",
    "EmployeeId",
    "MissionId",
    "VoyageId",
    "LineageId",
    "HarborId",
    "Path",
    "Template",
    "MeasuredUtc",
    "ExpiresUtc",
    "CleanedUtc",
    "Note",
)


@_attrs_define
class ScratchWorkspace:
    """
    Attributes:
        id (str):
        tenant_id (str):
        kind (ScratchWorkspaceKindEnum):
        status (ScratchWorkspaceStatusEnum):
        max_bytes (int):
        bytes_used (int):
        retention_days (int):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        user_id (None | str | Unset):
        employee_id (None | str | Unset):
        mission_id (None | str | Unset):
        voyage_id (None | str | Unset):
        lineage_id (None | str | Unset):
        harbor_id (None | str | Unset):
        path (None | str | Unset):
        template (None | str | Unset):
        measured_utc (datetime.datetime | None | Unset):
        expires_utc (datetime.datetime | None | Unset):
        cleaned_utc (datetime.datetime | None | Unset):
        note (None | str | Unset):
    """

    id: str
    tenant_id: str
    kind: ScratchWorkspaceKindEnum
    status: ScratchWorkspaceStatusEnum
    max_bytes: int
    bytes_used: int
    retention_days: int
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    user_id: None | str | Unset = UNSET
    employee_id: None | str | Unset = UNSET
    mission_id: None | str | Unset = UNSET
    voyage_id: None | str | Unset = UNSET
    lineage_id: None | str | Unset = UNSET
    harbor_id: None | str | Unset = UNSET
    path: None | str | Unset = UNSET
    template: None | str | Unset = UNSET
    measured_utc: datetime.datetime | None | Unset = UNSET
    expires_utc: datetime.datetime | None | Unset = UNSET
    cleaned_utc: datetime.datetime | None | Unset = UNSET
    note: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        tenant_id = self.tenant_id

        kind = self.kind.value

        status = self.status.value

        max_bytes = self.max_bytes

        bytes_used = self.bytes_used

        retention_days = self.retention_days

        created_utc = utc_text(self.created_utc)

        last_update_utc = utc_text(self.last_update_utc)

        user_id: None | str | Unset
        if isinstance(self.user_id, Unset):
            user_id = UNSET
        else:
            user_id = self.user_id

        employee_id: None | str | Unset
        if isinstance(self.employee_id, Unset):
            employee_id = UNSET
        else:
            employee_id = self.employee_id

        mission_id: None | str | Unset
        if isinstance(self.mission_id, Unset):
            mission_id = UNSET
        else:
            mission_id = self.mission_id

        voyage_id: None | str | Unset
        if isinstance(self.voyage_id, Unset):
            voyage_id = UNSET
        else:
            voyage_id = self.voyage_id

        lineage_id: None | str | Unset
        if isinstance(self.lineage_id, Unset):
            lineage_id = UNSET
        else:
            lineage_id = self.lineage_id

        harbor_id: None | str | Unset
        if isinstance(self.harbor_id, Unset):
            harbor_id = UNSET
        else:
            harbor_id = self.harbor_id

        path: None | str | Unset
        if isinstance(self.path, Unset):
            path = UNSET
        else:
            path = self.path

        template: None | str | Unset
        if isinstance(self.template, Unset):
            template = UNSET
        else:
            template = self.template

        measured_utc: None | str | Unset
        if isinstance(self.measured_utc, Unset):
            measured_utc = UNSET
        elif isinstance(self.measured_utc, datetime.datetime):
            measured_utc = utc_text(self.measured_utc)
        else:
            measured_utc = self.measured_utc

        expires_utc: None | str | Unset
        if isinstance(self.expires_utc, Unset):
            expires_utc = UNSET
        elif isinstance(self.expires_utc, datetime.datetime):
            expires_utc = utc_text(self.expires_utc)
        else:
            expires_utc = self.expires_utc

        cleaned_utc: None | str | Unset
        if isinstance(self.cleaned_utc, Unset):
            cleaned_utc = UNSET
        elif isinstance(self.cleaned_utc, datetime.datetime):
            cleaned_utc = utc_text(self.cleaned_utc)
        else:
            cleaned_utc = self.cleaned_utc

        note: None | str | Unset
        if isinstance(self.note, Unset):
            note = UNSET
        else:
            note = self.note

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "TenantId": tenant_id,
                "Kind": kind,
                "Status": status,
                "MaxBytes": max_bytes,
                "BytesUsed": bytes_used,
                "RetentionDays": retention_days,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if user_id is not UNSET:
            field_dict["UserId"] = user_id
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if mission_id is not UNSET:
            field_dict["MissionId"] = mission_id
        if voyage_id is not UNSET:
            field_dict["VoyageId"] = voyage_id
        if lineage_id is not UNSET:
            field_dict["LineageId"] = lineage_id
        if harbor_id is not UNSET:
            field_dict["HarborId"] = harbor_id
        if path is not UNSET:
            field_dict["Path"] = path
        if template is not UNSET:
            field_dict["Template"] = template
        if measured_utc is not UNSET:
            field_dict["MeasuredUtc"] = measured_utc
        if expires_utc is not UNSET:
            field_dict["ExpiresUtc"] = expires_utc
        if cleaned_utc is not UNSET:
            field_dict["CleanedUtc"] = cleaned_utc
        if note is not UNSET:
            field_dict["Note"] = note

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        tenant_id = d.pop("TenantId")

        kind = ScratchWorkspaceKindEnum(d.pop("Kind"))

        status = ScratchWorkspaceStatusEnum(d.pop("Status"))

        max_bytes = d.pop("MaxBytes")

        bytes_used = d.pop("BytesUsed")

        retention_days = d.pop("RetentionDays")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

        def _parse_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        user_id = _parse_user_id(d.pop("UserId", UNSET))

        def _parse_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_id = _parse_employee_id(d.pop("EmployeeId", UNSET))

        def _parse_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        mission_id = _parse_mission_id(d.pop("MissionId", UNSET))

        def _parse_voyage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        voyage_id = _parse_voyage_id(d.pop("VoyageId", UNSET))

        def _parse_lineage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        lineage_id = _parse_lineage_id(d.pop("LineageId", UNSET))

        def _parse_harbor_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        harbor_id = _parse_harbor_id(d.pop("HarborId", UNSET))

        def _parse_path(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        path = _parse_path(d.pop("Path", UNSET))

        def _parse_template(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        template = _parse_template(d.pop("Template", UNSET))

        def _parse_measured_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                measured_utc_type_0 = datetime.datetime.fromisoformat(data)

                return measured_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        measured_utc = _parse_measured_utc(d.pop("MeasuredUtc", UNSET))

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

        def _parse_cleaned_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                cleaned_utc_type_0 = datetime.datetime.fromisoformat(data)

                return cleaned_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        cleaned_utc = _parse_cleaned_utc(d.pop("CleanedUtc", UNSET))

        def _parse_note(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        note = _parse_note(d.pop("Note", UNSET))

        scratch_workspace = cls(
            id=id,
            tenant_id=tenant_id,
            kind=kind,
            status=status,
            max_bytes=max_bytes,
            bytes_used=bytes_used,
            retention_days=retention_days,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            user_id=user_id,
            employee_id=employee_id,
            mission_id=mission_id,
            voyage_id=voyage_id,
            lineage_id=lineage_id,
            harbor_id=harbor_id,
            path=path,
            template=template,
            measured_utc=measured_utc,
            expires_utc=expires_utc,
            cleaned_utc=cleaned_utc,
            note=note,
        )

        scratch_workspace.additional_properties = d
        return scratch_workspace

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
