from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.black_box_job_state_enum import BlackBoxJobStateEnum
from ..models.black_box_storage_target_enum import BlackBoxStorageTargetEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="BlackBoxStorageMigrationJob")

_WIRE_NAMES = camel_names(
    "Id",
    "State",
    "To",
    "DeleteSource",
    "BatchSize",
    "TotalEntries",
    "MigratedEntries",
    "FailedEntries",
    "BytesCopied",
    "CreatedUtc",
    "LastUpdateUtc",
    "From",
    "LastEntryId",
    "LastError",
    "StartedUtc",
    "FinishedUtc",
)


@_attrs_define
class BlackBoxStorageMigrationJob:
    """
    Attributes:
        id (str):
        state (BlackBoxJobStateEnum):
        to (BlackBoxStorageTargetEnum):
        delete_source (bool):
        batch_size (int):
        total_entries (int):
        migrated_entries (int):
        failed_entries (int):
        bytes_copied (int):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        from_ (BlackBoxStorageTargetEnum | None | Unset):
        last_entry_id (None | str | Unset):
        last_error (None | str | Unset):
        started_utc (datetime.datetime | None | Unset):
        finished_utc (datetime.datetime | None | Unset):
    """

    id: str
    state: BlackBoxJobStateEnum
    to: BlackBoxStorageTargetEnum
    delete_source: bool
    batch_size: int
    total_entries: int
    migrated_entries: int
    failed_entries: int
    bytes_copied: int
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    from_: BlackBoxStorageTargetEnum | None | Unset = UNSET
    last_entry_id: None | str | Unset = UNSET
    last_error: None | str | Unset = UNSET
    started_utc: datetime.datetime | None | Unset = UNSET
    finished_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        state = self.state.value

        to = self.to.value

        delete_source = self.delete_source

        batch_size = self.batch_size

        total_entries = self.total_entries

        migrated_entries = self.migrated_entries

        failed_entries = self.failed_entries

        bytes_copied = self.bytes_copied

        created_utc = utc_text(self.created_utc)

        last_update_utc = utc_text(self.last_update_utc)

        from_: None | str | Unset
        if isinstance(self.from_, Unset):
            from_ = UNSET
        elif isinstance(self.from_, BlackBoxStorageTargetEnum):
            from_ = self.from_.value
        else:
            from_ = self.from_

        last_entry_id: None | str | Unset
        if isinstance(self.last_entry_id, Unset):
            last_entry_id = UNSET
        else:
            last_entry_id = self.last_entry_id

        last_error: None | str | Unset
        if isinstance(self.last_error, Unset):
            last_error = UNSET
        else:
            last_error = self.last_error

        started_utc: None | str | Unset
        if isinstance(self.started_utc, Unset):
            started_utc = UNSET
        elif isinstance(self.started_utc, datetime.datetime):
            started_utc = utc_text(self.started_utc)
        else:
            started_utc = self.started_utc

        finished_utc: None | str | Unset
        if isinstance(self.finished_utc, Unset):
            finished_utc = UNSET
        elif isinstance(self.finished_utc, datetime.datetime):
            finished_utc = utc_text(self.finished_utc)
        else:
            finished_utc = self.finished_utc

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "State": state,
                "To": to,
                "DeleteSource": delete_source,
                "BatchSize": batch_size,
                "TotalEntries": total_entries,
                "MigratedEntries": migrated_entries,
                "FailedEntries": failed_entries,
                "BytesCopied": bytes_copied,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if from_ is not UNSET:
            field_dict["From"] = from_
        if last_entry_id is not UNSET:
            field_dict["LastEntryId"] = last_entry_id
        if last_error is not UNSET:
            field_dict["LastError"] = last_error
        if started_utc is not UNSET:
            field_dict["StartedUtc"] = started_utc
        if finished_utc is not UNSET:
            field_dict["FinishedUtc"] = finished_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        state = BlackBoxJobStateEnum(d.pop("State"))

        to = BlackBoxStorageTargetEnum(d.pop("To"))

        delete_source = d.pop("DeleteSource")

        batch_size = d.pop("BatchSize")

        total_entries = d.pop("TotalEntries")

        migrated_entries = d.pop("MigratedEntries")

        failed_entries = d.pop("FailedEntries")

        bytes_copied = d.pop("BytesCopied")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

        def _parse_from_(data: object) -> BlackBoxStorageTargetEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                from_type_0 = BlackBoxStorageTargetEnum(data)

                return from_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(BlackBoxStorageTargetEnum | None | Unset, data)

        from_ = _parse_from_(d.pop("From", UNSET))

        def _parse_last_entry_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        last_entry_id = _parse_last_entry_id(d.pop("LastEntryId", UNSET))

        def _parse_last_error(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        last_error = _parse_last_error(d.pop("LastError", UNSET))

        def _parse_started_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                started_utc_type_0 = datetime.datetime.fromisoformat(data)

                return started_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        started_utc = _parse_started_utc(d.pop("StartedUtc", UNSET))

        def _parse_finished_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                finished_utc_type_0 = datetime.datetime.fromisoformat(data)

                return finished_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        finished_utc = _parse_finished_utc(d.pop("FinishedUtc", UNSET))

        black_box_storage_migration_job = cls(
            id=id,
            state=state,
            to=to,
            delete_source=delete_source,
            batch_size=batch_size,
            total_entries=total_entries,
            migrated_entries=migrated_entries,
            failed_entries=failed_entries,
            bytes_copied=bytes_copied,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            from_=from_,
            last_entry_id=last_entry_id,
            last_error=last_error,
            started_utc=started_utc,
            finished_utc=finished_utc,
        )

        black_box_storage_migration_job.additional_properties = d
        return black_box_storage_migration_job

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
