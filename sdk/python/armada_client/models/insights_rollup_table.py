from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="InsightsRollupTable")

_WIRE_NAMES = camel_names(
    "Table",
    "RolledUtc",
    "LagSeconds",
)


@_attrs_define
class InsightsRollupTable:
    """
    Attributes:
        table (str):
        rolled_utc (datetime.datetime | None | Unset):
        lag_seconds (float | None | Unset):
    """

    table: str
    rolled_utc: datetime.datetime | None | Unset = UNSET
    lag_seconds: float | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        table = self.table

        rolled_utc: None | str | Unset
        if isinstance(self.rolled_utc, Unset):
            rolled_utc = UNSET
        elif isinstance(self.rolled_utc, datetime.datetime):
            rolled_utc = utc_text(self.rolled_utc)
        else:
            rolled_utc = self.rolled_utc

        lag_seconds: float | None | Unset
        if isinstance(self.lag_seconds, Unset):
            lag_seconds = UNSET
        else:
            lag_seconds = self.lag_seconds

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Table": table,
            }
        )
        if rolled_utc is not UNSET:
            field_dict["RolledUtc"] = rolled_utc
        if lag_seconds is not UNSET:
            field_dict["LagSeconds"] = lag_seconds

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        table = d.pop("Table")

        def _parse_rolled_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                rolled_utc_type_0 = datetime.datetime.fromisoformat(data)

                return rolled_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        rolled_utc = _parse_rolled_utc(d.pop("RolledUtc", UNSET))

        def _parse_lag_seconds(data: object) -> float | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(float | None | Unset, data)

        lag_seconds = _parse_lag_seconds(d.pop("LagSeconds", UNSET))

        insights_rollup_table = cls(
            table=table,
            rolled_utc=rolled_utc,
            lag_seconds=lag_seconds,
        )

        insights_rollup_table.additional_properties = d
        return insights_rollup_table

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
