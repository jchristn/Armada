from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="BlackBoxGcReport")

_WIRE_NAMES = camel_names(
    "DryRun",
    "StartedUtc",
    "DurationMs",
    "Expired",
    "Evicted",
    "Cascaded",
    "RetriedDeletes",
    "OrphansRemoved",
    "ObjectsMissing",
    "BytesFreed",
    "Failures",
    "CandidateEntryIds",
    "Errors",
    "FinishedUtc",
)


@_attrs_define
class BlackBoxGcReport:
    """
    Attributes:
        dry_run (bool):
        started_utc (datetime.datetime):
        duration_ms (int):
        expired (int):
        evicted (int):
        cascaded (int):
        retried_deletes (int):
        orphans_removed (int):
        objects_missing (int):
        bytes_freed (int):
        failures (int):
        candidate_entry_ids (list[str]):
        errors (list[str]):
        finished_utc (datetime.datetime | None | Unset):
    """

    dry_run: bool
    started_utc: datetime.datetime
    duration_ms: int
    expired: int
    evicted: int
    cascaded: int
    retried_deletes: int
    orphans_removed: int
    objects_missing: int
    bytes_freed: int
    failures: int
    candidate_entry_ids: list[str]
    errors: list[str]
    finished_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        dry_run = self.dry_run

        started_utc = utc_text(self.started_utc)

        duration_ms = self.duration_ms

        expired = self.expired

        evicted = self.evicted

        cascaded = self.cascaded

        retried_deletes = self.retried_deletes

        orphans_removed = self.orphans_removed

        objects_missing = self.objects_missing

        bytes_freed = self.bytes_freed

        failures = self.failures

        candidate_entry_ids = self.candidate_entry_ids

        errors = self.errors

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
                "DryRun": dry_run,
                "StartedUtc": started_utc,
                "DurationMs": duration_ms,
                "Expired": expired,
                "Evicted": evicted,
                "Cascaded": cascaded,
                "RetriedDeletes": retried_deletes,
                "OrphansRemoved": orphans_removed,
                "ObjectsMissing": objects_missing,
                "BytesFreed": bytes_freed,
                "Failures": failures,
                "CandidateEntryIds": candidate_entry_ids,
                "Errors": errors,
            }
        )
        if finished_utc is not UNSET:
            field_dict["FinishedUtc"] = finished_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        dry_run = d.pop("DryRun")

        started_utc = datetime.datetime.fromisoformat(d.pop("StartedUtc"))

        duration_ms = d.pop("DurationMs")

        expired = d.pop("Expired")

        evicted = d.pop("Evicted")

        cascaded = d.pop("Cascaded")

        retried_deletes = d.pop("RetriedDeletes")

        orphans_removed = d.pop("OrphansRemoved")

        objects_missing = d.pop("ObjectsMissing")

        bytes_freed = d.pop("BytesFreed")

        failures = d.pop("Failures")

        candidate_entry_ids = cast(list[str], d.pop("CandidateEntryIds"))

        errors = cast(list[str], d.pop("Errors"))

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

        black_box_gc_report = cls(
            dry_run=dry_run,
            started_utc=started_utc,
            duration_ms=duration_ms,
            expired=expired,
            evicted=evicted,
            cascaded=cascaded,
            retried_deletes=retried_deletes,
            orphans_removed=orphans_removed,
            objects_missing=objects_missing,
            bytes_freed=bytes_freed,
            failures=failures,
            candidate_entry_ids=candidate_entry_ids,
            errors=errors,
            finished_utc=finished_utc,
        )

        black_box_gc_report.additional_properties = d
        return black_box_gc_report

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
