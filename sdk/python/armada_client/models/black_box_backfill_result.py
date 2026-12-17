from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.black_box_capture_mode_enum import BlackBoxCaptureModeEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="BlackBoxBackfillResult")

_WIRE_NAMES = camel_names(
    "Mode",
    "Scanned",
    "Captured",
    "Skipped",
    "Failed",
    "EnrichmentRequeued",
    "StartedUtc",
    "FinishedUtc",
)


@_attrs_define
class BlackBoxBackfillResult:
    """
    Attributes:
        mode (BlackBoxCaptureModeEnum):
        scanned (int):
        captured (int):
        skipped (int):
        failed (int):
        enrichment_requeued (int):
        started_utc (datetime.datetime):
        finished_utc (datetime.datetime | None | Unset):
    """

    mode: BlackBoxCaptureModeEnum
    scanned: int
    captured: int
    skipped: int
    failed: int
    enrichment_requeued: int
    started_utc: datetime.datetime
    finished_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        mode = self.mode.value

        scanned = self.scanned

        captured = self.captured

        skipped = self.skipped

        failed = self.failed

        enrichment_requeued = self.enrichment_requeued

        started_utc = utc_text(self.started_utc)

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
                "Mode": mode,
                "Scanned": scanned,
                "Captured": captured,
                "Skipped": skipped,
                "Failed": failed,
                "EnrichmentRequeued": enrichment_requeued,
                "StartedUtc": started_utc,
            }
        )
        if finished_utc is not UNSET:
            field_dict["FinishedUtc"] = finished_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        mode = BlackBoxCaptureModeEnum(d.pop("Mode"))

        scanned = d.pop("Scanned")

        captured = d.pop("Captured")

        skipped = d.pop("Skipped")

        failed = d.pop("Failed")

        enrichment_requeued = d.pop("EnrichmentRequeued")

        started_utc = datetime.datetime.fromisoformat(d.pop("StartedUtc"))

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

        black_box_backfill_result = cls(
            mode=mode,
            scanned=scanned,
            captured=captured,
            skipped=skipped,
            failed=failed,
            enrichment_requeued=enrichment_requeued,
            started_utc=started_utc,
            finished_utc=finished_utc,
        )

        black_box_backfill_result.additional_properties = d
        return black_box_backfill_result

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
