from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.insights_rollup_table import InsightsRollupTable


T = TypeVar("T", bound="InsightsRollupStatus")

_WIRE_NAMES = camel_names(
    "Tables",
    "TimeZone",
    "Healthy",
    "LastPassUtc",
    "LastPassMs",
    "Problem",
)


@_attrs_define
class InsightsRollupStatus:
    """
    Attributes:
        tables (list[InsightsRollupTable]):
        time_zone (str):
        healthy (bool):
        last_pass_utc (datetime.datetime | None | Unset):
        last_pass_ms (int | None | Unset):
        problem (None | str | Unset):
    """

    tables: list[InsightsRollupTable]
    time_zone: str
    healthy: bool
    last_pass_utc: datetime.datetime | None | Unset = UNSET
    last_pass_ms: int | None | Unset = UNSET
    problem: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        tables = []
        for tables_item_data in self.tables:
            tables_item = tables_item_data.to_dict()
            tables.append(tables_item)

        time_zone = self.time_zone

        healthy = self.healthy

        last_pass_utc: None | str | Unset
        if isinstance(self.last_pass_utc, Unset):
            last_pass_utc = UNSET
        elif isinstance(self.last_pass_utc, datetime.datetime):
            last_pass_utc = utc_text(self.last_pass_utc)
        else:
            last_pass_utc = self.last_pass_utc

        last_pass_ms: int | None | Unset
        if isinstance(self.last_pass_ms, Unset):
            last_pass_ms = UNSET
        else:
            last_pass_ms = self.last_pass_ms

        problem: None | str | Unset
        if isinstance(self.problem, Unset):
            problem = UNSET
        else:
            problem = self.problem

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Tables": tables,
                "TimeZone": time_zone,
                "Healthy": healthy,
            }
        )
        if last_pass_utc is not UNSET:
            field_dict["LastPassUtc"] = last_pass_utc
        if last_pass_ms is not UNSET:
            field_dict["LastPassMs"] = last_pass_ms
        if problem is not UNSET:
            field_dict["Problem"] = problem

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.insights_rollup_table import InsightsRollupTable  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        tables = []
        _tables = d.pop("Tables")
        for tables_item_data in _tables:
            tables_item = InsightsRollupTable.from_dict(tables_item_data)

            tables.append(tables_item)

        time_zone = d.pop("TimeZone")

        healthy = d.pop("Healthy")

        def _parse_last_pass_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                last_pass_utc_type_0 = datetime.datetime.fromisoformat(data)

                return last_pass_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        last_pass_utc = _parse_last_pass_utc(d.pop("LastPassUtc", UNSET))

        def _parse_last_pass_ms(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        last_pass_ms = _parse_last_pass_ms(d.pop("LastPassMs", UNSET))

        def _parse_problem(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        problem = _parse_problem(d.pop("Problem", UNSET))

        insights_rollup_status = cls(
            tables=tables,
            time_zone=time_zone,
            healthy=healthy,
            last_pass_utc=last_pass_utc,
            last_pass_ms=last_pass_ms,
            problem=problem,
        )

        insights_rollup_status.additional_properties = d
        return insights_rollup_status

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
