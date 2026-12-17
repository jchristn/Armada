from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.storage_file import StorageFile


T = TypeVar("T", bound="StorageLocation")

_WIRE_NAMES = camel_names(
    "Category",
    "Path",
    "FileCount",
    "Status",
    "Warnings",
    "LargestFiles",
    "EntityId",
    "Activity",
    "Bytes",
    "OldestWriteUtc",
    "NewestWriteUtc",
)


@_attrs_define
class StorageLocation:
    """
    Attributes:
        category (str):
        path (str):
        file_count (int):
        status (str):
        warnings (list[str]):
        largest_files (list[StorageFile]):
        entity_id (None | str | Unset):
        activity (None | str | Unset):
        bytes_ (int | None | Unset):
        oldest_write_utc (datetime.datetime | None | Unset):
        newest_write_utc (datetime.datetime | None | Unset):
    """

    category: str
    path: str
    file_count: int
    status: str
    warnings: list[str]
    largest_files: list[StorageFile]
    entity_id: None | str | Unset = UNSET
    activity: None | str | Unset = UNSET
    bytes_: int | None | Unset = UNSET
    oldest_write_utc: datetime.datetime | None | Unset = UNSET
    newest_write_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        category = self.category

        path = self.path

        file_count = self.file_count

        status = self.status

        warnings = self.warnings

        largest_files = []
        for largest_files_item_data in self.largest_files:
            largest_files_item = largest_files_item_data.to_dict()
            largest_files.append(largest_files_item)

        entity_id: None | str | Unset
        if isinstance(self.entity_id, Unset):
            entity_id = UNSET
        else:
            entity_id = self.entity_id

        activity: None | str | Unset
        if isinstance(self.activity, Unset):
            activity = UNSET
        else:
            activity = self.activity

        bytes_: int | None | Unset
        if isinstance(self.bytes_, Unset):
            bytes_ = UNSET
        else:
            bytes_ = self.bytes_

        oldest_write_utc: None | str | Unset
        if isinstance(self.oldest_write_utc, Unset):
            oldest_write_utc = UNSET
        elif isinstance(self.oldest_write_utc, datetime.datetime):
            oldest_write_utc = utc_text(self.oldest_write_utc)
        else:
            oldest_write_utc = self.oldest_write_utc

        newest_write_utc: None | str | Unset
        if isinstance(self.newest_write_utc, Unset):
            newest_write_utc = UNSET
        elif isinstance(self.newest_write_utc, datetime.datetime):
            newest_write_utc = utc_text(self.newest_write_utc)
        else:
            newest_write_utc = self.newest_write_utc

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Category": category,
                "Path": path,
                "FileCount": file_count,
                "Status": status,
                "Warnings": warnings,
                "LargestFiles": largest_files,
            }
        )
        if entity_id is not UNSET:
            field_dict["EntityId"] = entity_id
        if activity is not UNSET:
            field_dict["Activity"] = activity
        if bytes_ is not UNSET:
            field_dict["Bytes"] = bytes_
        if oldest_write_utc is not UNSET:
            field_dict["OldestWriteUtc"] = oldest_write_utc
        if newest_write_utc is not UNSET:
            field_dict["NewestWriteUtc"] = newest_write_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.storage_file import StorageFile  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        category = d.pop("Category")

        path = d.pop("Path")

        file_count = d.pop("FileCount")

        status = d.pop("Status")

        warnings = cast(list[str], d.pop("Warnings"))

        largest_files = []
        _largest_files = d.pop("LargestFiles")
        for largest_files_item_data in _largest_files:
            largest_files_item = StorageFile.from_dict(largest_files_item_data)

            largest_files.append(largest_files_item)

        def _parse_entity_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        entity_id = _parse_entity_id(d.pop("EntityId", UNSET))

        def _parse_activity(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        activity = _parse_activity(d.pop("Activity", UNSET))

        def _parse_bytes_(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        bytes_ = _parse_bytes_(d.pop("Bytes", UNSET))

        def _parse_oldest_write_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                oldest_write_utc_type_0 = datetime.datetime.fromisoformat(data)

                return oldest_write_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        oldest_write_utc = _parse_oldest_write_utc(d.pop("OldestWriteUtc", UNSET))

        def _parse_newest_write_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                newest_write_utc_type_0 = datetime.datetime.fromisoformat(data)

                return newest_write_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        newest_write_utc = _parse_newest_write_utc(d.pop("NewestWriteUtc", UNSET))

        storage_location = cls(
            category=category,
            path=path,
            file_count=file_count,
            status=status,
            warnings=warnings,
            largest_files=largest_files,
            entity_id=entity_id,
            activity=activity,
            bytes_=bytes_,
            oldest_write_utc=oldest_write_utc,
            newest_write_utc=newest_write_utc,
        )

        storage_location.additional_properties = d
        return storage_location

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
