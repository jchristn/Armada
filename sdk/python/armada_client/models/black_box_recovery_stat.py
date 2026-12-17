from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="BlackBoxRecoveryStat")

_WIRE_NAMES = camel_names(
    "PathId",
    "Runs",
    "Succeeded",
    "Failed",
    "Pending",
    "Expired",
    "RuleId",
    "SuccessRate",
    "LastRunUtc",
)


@_attrs_define
class BlackBoxRecoveryStat:
    """
    Attributes:
        path_id (str):
        runs (int):
        succeeded (int):
        failed (int):
        pending (int):
        expired (int):
        rule_id (None | str | Unset):
        success_rate (float | None | Unset):
        last_run_utc (datetime.datetime | None | Unset):
    """

    path_id: str
    runs: int
    succeeded: int
    failed: int
    pending: int
    expired: int
    rule_id: None | str | Unset = UNSET
    success_rate: float | None | Unset = UNSET
    last_run_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        path_id = self.path_id

        runs = self.runs

        succeeded = self.succeeded

        failed = self.failed

        pending = self.pending

        expired = self.expired

        rule_id: None | str | Unset
        if isinstance(self.rule_id, Unset):
            rule_id = UNSET
        else:
            rule_id = self.rule_id

        success_rate: float | None | Unset
        if isinstance(self.success_rate, Unset):
            success_rate = UNSET
        else:
            success_rate = self.success_rate

        last_run_utc: None | str | Unset
        if isinstance(self.last_run_utc, Unset):
            last_run_utc = UNSET
        elif isinstance(self.last_run_utc, datetime.datetime):
            last_run_utc = utc_text(self.last_run_utc)
        else:
            last_run_utc = self.last_run_utc

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "PathId": path_id,
                "Runs": runs,
                "Succeeded": succeeded,
                "Failed": failed,
                "Pending": pending,
                "Expired": expired,
            }
        )
        if rule_id is not UNSET:
            field_dict["RuleId"] = rule_id
        if success_rate is not UNSET:
            field_dict["SuccessRate"] = success_rate
        if last_run_utc is not UNSET:
            field_dict["LastRunUtc"] = last_run_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        path_id = d.pop("PathId")

        runs = d.pop("Runs")

        succeeded = d.pop("Succeeded")

        failed = d.pop("Failed")

        pending = d.pop("Pending")

        expired = d.pop("Expired")

        def _parse_rule_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        rule_id = _parse_rule_id(d.pop("RuleId", UNSET))

        def _parse_success_rate(data: object) -> float | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(float | None | Unset, data)

        success_rate = _parse_success_rate(d.pop("SuccessRate", UNSET))

        def _parse_last_run_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                last_run_utc_type_0 = datetime.datetime.fromisoformat(data)

                return last_run_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        last_run_utc = _parse_last_run_utc(d.pop("LastRunUtc", UNSET))

        black_box_recovery_stat = cls(
            path_id=path_id,
            runs=runs,
            succeeded=succeeded,
            failed=failed,
            pending=pending,
            expired=expired,
            rule_id=rule_id,
            success_rate=success_rate,
            last_run_utc=last_run_utc,
        )

        black_box_recovery_stat.additional_properties = d
        return black_box_recovery_stat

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
