from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="BudgetStatus")

_WIRE_NAMES = camel_names(
    "Limit",
    "Estimated",
    "Reached",
    "Used",
    "Note",
    "PeriodStartUtc",
    "PeriodEndUtc",
    "FreezeId",
)


@_attrs_define
class BudgetStatus:
    """
    Attributes:
        limit (float):
        estimated (bool):
        reached (bool):
        used (float | None | Unset):
        note (None | str | Unset):
        period_start_utc (datetime.datetime | None | Unset):
        period_end_utc (datetime.datetime | None | Unset):
        freeze_id (None | str | Unset):
    """

    limit: float
    estimated: bool
    reached: bool
    used: float | None | Unset = UNSET
    note: None | str | Unset = UNSET
    period_start_utc: datetime.datetime | None | Unset = UNSET
    period_end_utc: datetime.datetime | None | Unset = UNSET
    freeze_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        limit = self.limit

        estimated = self.estimated

        reached = self.reached

        used: float | None | Unset
        if isinstance(self.used, Unset):
            used = UNSET
        else:
            used = self.used

        note: None | str | Unset
        if isinstance(self.note, Unset):
            note = UNSET
        else:
            note = self.note

        period_start_utc: None | str | Unset
        if isinstance(self.period_start_utc, Unset):
            period_start_utc = UNSET
        elif isinstance(self.period_start_utc, datetime.datetime):
            period_start_utc = utc_text(self.period_start_utc)
        else:
            period_start_utc = self.period_start_utc

        period_end_utc: None | str | Unset
        if isinstance(self.period_end_utc, Unset):
            period_end_utc = UNSET
        elif isinstance(self.period_end_utc, datetime.datetime):
            period_end_utc = utc_text(self.period_end_utc)
        else:
            period_end_utc = self.period_end_utc

        freeze_id: None | str | Unset
        if isinstance(self.freeze_id, Unset):
            freeze_id = UNSET
        else:
            freeze_id = self.freeze_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Limit": limit,
                "Estimated": estimated,
                "Reached": reached,
            }
        )
        if used is not UNSET:
            field_dict["Used"] = used
        if note is not UNSET:
            field_dict["Note"] = note
        if period_start_utc is not UNSET:
            field_dict["PeriodStartUtc"] = period_start_utc
        if period_end_utc is not UNSET:
            field_dict["PeriodEndUtc"] = period_end_utc
        if freeze_id is not UNSET:
            field_dict["FreezeId"] = freeze_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        limit = d.pop("Limit")

        estimated = d.pop("Estimated")

        reached = d.pop("Reached")

        def _parse_used(data: object) -> float | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(float | None | Unset, data)

        used = _parse_used(d.pop("Used", UNSET))

        def _parse_note(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        note = _parse_note(d.pop("Note", UNSET))

        def _parse_period_start_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                period_start_utc_type_0 = datetime.datetime.fromisoformat(data)

                return period_start_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        period_start_utc = _parse_period_start_utc(d.pop("PeriodStartUtc", UNSET))

        def _parse_period_end_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                period_end_utc_type_0 = datetime.datetime.fromisoformat(data)

                return period_end_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        period_end_utc = _parse_period_end_utc(d.pop("PeriodEndUtc", UNSET))

        def _parse_freeze_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        freeze_id = _parse_freeze_id(d.pop("FreezeId", UNSET))

        budget_status = cls(
            limit=limit,
            estimated=estimated,
            reached=reached,
            used=used,
            note=note,
            period_start_utc=period_start_utc,
            period_end_utc=period_end_utc,
            freeze_id=freeze_id,
        )

        budget_status.additional_properties = d
        return budget_status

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
