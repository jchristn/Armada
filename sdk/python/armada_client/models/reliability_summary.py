from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.reliability_summary_row import ReliabilitySummaryRow


T = TypeVar("T", bound="ReliabilitySummary")

_WIRE_NAMES = camel_names(
    "FromUtc",
    "ToUtc",
    "OutcomesRead",
    "Truncated",
    "Totals",
    "Rows",
    "TotalRecords",
    "MaxResults",
    "Skip",
    "ContinuationToken",
)


@_attrs_define
class ReliabilitySummary:
    """
    Attributes:
        from_utc (datetime.datetime):
        to_utc (datetime.datetime):
        outcomes_read (int):
        truncated (bool):
        totals (ReliabilitySummaryRow):
        rows (list[ReliabilitySummaryRow]):
        total_records (int):
        max_results (int | None | Unset):
        skip (int | None | Unset):
        continuation_token (None | str | Unset):
    """

    from_utc: datetime.datetime
    to_utc: datetime.datetime
    outcomes_read: int
    truncated: bool
    totals: ReliabilitySummaryRow
    rows: list[ReliabilitySummaryRow]
    total_records: int
    max_results: int | None | Unset = UNSET
    skip: int | None | Unset = UNSET
    continuation_token: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from_utc = utc_text(self.from_utc)

        to_utc = utc_text(self.to_utc)

        outcomes_read = self.outcomes_read

        truncated = self.truncated

        totals = self.totals.to_dict()

        rows = []
        for rows_item_data in self.rows:
            rows_item = rows_item_data.to_dict()
            rows.append(rows_item)

        total_records = self.total_records

        max_results: int | None | Unset
        if isinstance(self.max_results, Unset):
            max_results = UNSET
        else:
            max_results = self.max_results

        skip: int | None | Unset
        if isinstance(self.skip, Unset):
            skip = UNSET
        else:
            skip = self.skip

        continuation_token: None | str | Unset
        if isinstance(self.continuation_token, Unset):
            continuation_token = UNSET
        else:
            continuation_token = self.continuation_token

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "FromUtc": from_utc,
                "ToUtc": to_utc,
                "OutcomesRead": outcomes_read,
                "Truncated": truncated,
                "Totals": totals,
                "Rows": rows,
                "TotalRecords": total_records,
            }
        )
        if max_results is not UNSET:
            field_dict["MaxResults"] = max_results
        if skip is not UNSET:
            field_dict["Skip"] = skip
        if continuation_token is not UNSET:
            field_dict["ContinuationToken"] = continuation_token

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.reliability_summary_row import ReliabilitySummaryRow  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        from_utc = datetime.datetime.fromisoformat(d.pop("FromUtc"))

        to_utc = datetime.datetime.fromisoformat(d.pop("ToUtc"))

        outcomes_read = d.pop("OutcomesRead")

        truncated = d.pop("Truncated")

        totals = ReliabilitySummaryRow.from_dict(d.pop("Totals"))

        rows = []
        _rows = d.pop("Rows")
        for rows_item_data in _rows:
            rows_item = ReliabilitySummaryRow.from_dict(rows_item_data)

            rows.append(rows_item)

        total_records = d.pop("TotalRecords")

        def _parse_max_results(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_results = _parse_max_results(d.pop("MaxResults", UNSET))

        def _parse_skip(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        skip = _parse_skip(d.pop("Skip", UNSET))

        def _parse_continuation_token(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        continuation_token = _parse_continuation_token(d.pop("ContinuationToken", UNSET))

        reliability_summary = cls(
            from_utc=from_utc,
            to_utc=to_utc,
            outcomes_read=outcomes_read,
            truncated=truncated,
            totals=totals,
            rows=rows,
            total_records=total_records,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
        )

        reliability_summary.additional_properties = d
        return reliability_summary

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
