from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.black_box_gc_report import BlackBoxGcReport
    from ..models.black_box_retention_settings import BlackBoxRetentionSettings


T = TypeVar("T", bound="BlackBoxRetentionStatus")

_WIRE_NAMES = camel_names(
    "Policy",
    "TotalEntries",
    "TotalBytes",
    "PinnedEntries",
    "DeletingEntries",
    "ExpiredEntries",
    "LastRun",
    "NextRunUtc",
)


@_attrs_define
class BlackBoxRetentionStatus:
    """
    Attributes:
        policy (BlackBoxRetentionSettings):
        total_entries (int):
        total_bytes (int):
        pinned_entries (int):
        deleting_entries (int):
        expired_entries (int):
        last_run (BlackBoxGcReport | None | Unset):
        next_run_utc (datetime.datetime | None | Unset):
    """

    policy: BlackBoxRetentionSettings
    total_entries: int
    total_bytes: int
    pinned_entries: int
    deleting_entries: int
    expired_entries: int
    last_run: BlackBoxGcReport | None | Unset = UNSET
    next_run_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.black_box_gc_report import BlackBoxGcReport  # noqa: PLC0415

        policy = self.policy.to_dict()

        total_entries = self.total_entries

        total_bytes = self.total_bytes

        pinned_entries = self.pinned_entries

        deleting_entries = self.deleting_entries

        expired_entries = self.expired_entries

        last_run: dict[str, Any] | None | Unset
        if isinstance(self.last_run, Unset):
            last_run = UNSET
        elif isinstance(self.last_run, BlackBoxGcReport):
            last_run = self.last_run.to_dict()
        else:
            last_run = self.last_run

        next_run_utc: None | str | Unset
        if isinstance(self.next_run_utc, Unset):
            next_run_utc = UNSET
        elif isinstance(self.next_run_utc, datetime.datetime):
            next_run_utc = utc_text(self.next_run_utc)
        else:
            next_run_utc = self.next_run_utc

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Policy": policy,
                "TotalEntries": total_entries,
                "TotalBytes": total_bytes,
                "PinnedEntries": pinned_entries,
                "DeletingEntries": deleting_entries,
                "ExpiredEntries": expired_entries,
            }
        )
        if last_run is not UNSET:
            field_dict["LastRun"] = last_run
        if next_run_utc is not UNSET:
            field_dict["NextRunUtc"] = next_run_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.black_box_gc_report import BlackBoxGcReport  # noqa: PLC0415
        from ..models.black_box_retention_settings import BlackBoxRetentionSettings  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        policy = BlackBoxRetentionSettings.from_dict(d.pop("Policy"))

        total_entries = d.pop("TotalEntries")

        total_bytes = d.pop("TotalBytes")

        pinned_entries = d.pop("PinnedEntries")

        deleting_entries = d.pop("DeletingEntries")

        expired_entries = d.pop("ExpiredEntries")

        def _parse_last_run(data: object) -> BlackBoxGcReport | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                last_run_type_0 = BlackBoxGcReport.from_dict(data)

                return last_run_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(BlackBoxGcReport | None | Unset, data)

        last_run = _parse_last_run(d.pop("LastRun", UNSET))

        def _parse_next_run_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                next_run_utc_type_0 = datetime.datetime.fromisoformat(data)

                return next_run_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        next_run_utc = _parse_next_run_utc(d.pop("NextRunUtc", UNSET))

        black_box_retention_status = cls(
            policy=policy,
            total_entries=total_entries,
            total_bytes=total_bytes,
            pinned_entries=pinned_entries,
            deleting_entries=deleting_entries,
            expired_entries=expired_entries,
            last_run=last_run,
            next_run_utc=next_run_utc,
        )

        black_box_retention_status.additional_properties = d
        return black_box_retention_status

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
