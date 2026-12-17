from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.server_rebuild_status_enum import ServerRebuildStatusEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="ServerRebuildStatus")

_WIRE_NAMES = camel_names(
    "RebuildId",
    "Status",
    "StartedUtc",
    "Log",
    "Slot",
    "PreviousSlot",
    "Sha",
    "Ref",
    "BackupPath",
    "PreRebuildSchemaVersion",
    "CompletedUtc",
    "Error",
)


@_attrs_define
class ServerRebuildStatus:
    """
    Attributes:
        rebuild_id (str):
        status (ServerRebuildStatusEnum):
        started_utc (datetime.datetime):
        log (str):
        slot (None | str | Unset):
        previous_slot (None | str | Unset):
        sha (None | str | Unset):
        ref (None | str | Unset):
        backup_path (None | str | Unset):
        pre_rebuild_schema_version (int | None | Unset):
        completed_utc (datetime.datetime | None | Unset):
        error (None | str | Unset):
    """

    rebuild_id: str
    status: ServerRebuildStatusEnum
    started_utc: datetime.datetime
    log: str
    slot: None | str | Unset = UNSET
    previous_slot: None | str | Unset = UNSET
    sha: None | str | Unset = UNSET
    ref: None | str | Unset = UNSET
    backup_path: None | str | Unset = UNSET
    pre_rebuild_schema_version: int | None | Unset = UNSET
    completed_utc: datetime.datetime | None | Unset = UNSET
    error: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        rebuild_id = self.rebuild_id

        status = self.status.value

        started_utc = utc_text(self.started_utc)

        log = self.log

        slot: None | str | Unset
        if isinstance(self.slot, Unset):
            slot = UNSET
        else:
            slot = self.slot

        previous_slot: None | str | Unset
        if isinstance(self.previous_slot, Unset):
            previous_slot = UNSET
        else:
            previous_slot = self.previous_slot

        sha: None | str | Unset
        if isinstance(self.sha, Unset):
            sha = UNSET
        else:
            sha = self.sha

        ref: None | str | Unset
        if isinstance(self.ref, Unset):
            ref = UNSET
        else:
            ref = self.ref

        backup_path: None | str | Unset
        if isinstance(self.backup_path, Unset):
            backup_path = UNSET
        else:
            backup_path = self.backup_path

        pre_rebuild_schema_version: int | None | Unset
        if isinstance(self.pre_rebuild_schema_version, Unset):
            pre_rebuild_schema_version = UNSET
        else:
            pre_rebuild_schema_version = self.pre_rebuild_schema_version

        completed_utc: None | str | Unset
        if isinstance(self.completed_utc, Unset):
            completed_utc = UNSET
        elif isinstance(self.completed_utc, datetime.datetime):
            completed_utc = utc_text(self.completed_utc)
        else:
            completed_utc = self.completed_utc

        error: None | str | Unset
        if isinstance(self.error, Unset):
            error = UNSET
        else:
            error = self.error

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "RebuildId": rebuild_id,
                "Status": status,
                "StartedUtc": started_utc,
                "Log": log,
            }
        )
        if slot is not UNSET:
            field_dict["Slot"] = slot
        if previous_slot is not UNSET:
            field_dict["PreviousSlot"] = previous_slot
        if sha is not UNSET:
            field_dict["Sha"] = sha
        if ref is not UNSET:
            field_dict["Ref"] = ref
        if backup_path is not UNSET:
            field_dict["BackupPath"] = backup_path
        if pre_rebuild_schema_version is not UNSET:
            field_dict["PreRebuildSchemaVersion"] = pre_rebuild_schema_version
        if completed_utc is not UNSET:
            field_dict["CompletedUtc"] = completed_utc
        if error is not UNSET:
            field_dict["Error"] = error

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        rebuild_id = d.pop("RebuildId")

        status = ServerRebuildStatusEnum(d.pop("Status"))

        started_utc = datetime.datetime.fromisoformat(d.pop("StartedUtc"))

        log = d.pop("Log")

        def _parse_slot(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        slot = _parse_slot(d.pop("Slot", UNSET))

        def _parse_previous_slot(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        previous_slot = _parse_previous_slot(d.pop("PreviousSlot", UNSET))

        def _parse_sha(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        sha = _parse_sha(d.pop("Sha", UNSET))

        def _parse_ref(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        ref = _parse_ref(d.pop("Ref", UNSET))

        def _parse_backup_path(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        backup_path = _parse_backup_path(d.pop("BackupPath", UNSET))

        def _parse_pre_rebuild_schema_version(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        pre_rebuild_schema_version = _parse_pre_rebuild_schema_version(d.pop("PreRebuildSchemaVersion", UNSET))

        def _parse_completed_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                completed_utc_type_0 = datetime.datetime.fromisoformat(data)

                return completed_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        completed_utc = _parse_completed_utc(d.pop("CompletedUtc", UNSET))

        def _parse_error(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        error = _parse_error(d.pop("Error", UNSET))

        server_rebuild_status = cls(
            rebuild_id=rebuild_id,
            status=status,
            started_utc=started_utc,
            log=log,
            slot=slot,
            previous_slot=previous_slot,
            sha=sha,
            ref=ref,
            backup_path=backup_path,
            pre_rebuild_schema_version=pre_rebuild_schema_version,
            completed_utc=completed_utc,
            error=error,
        )

        server_rebuild_status.additional_properties = d
        return server_rebuild_status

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
