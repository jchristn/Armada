from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.black_box_auto_recovery_kind_enum import BlackBoxAutoRecoveryKindEnum
from ..models.black_box_recovery_outcome_enum import BlackBoxRecoveryOutcomeEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="BlackBoxAutoRecovery")

_WIRE_NAMES = camel_names(
    "Kind",
    "Attempts",
    "Outcome",
    "LastUtc",
    "Detail",
)


@_attrs_define
class BlackBoxAutoRecovery:
    """
    Attributes:
        kind (BlackBoxAutoRecoveryKindEnum):
        attempts (int):
        outcome (BlackBoxRecoveryOutcomeEnum):
        last_utc (datetime.datetime | None | Unset):
        detail (None | str | Unset):
    """

    kind: BlackBoxAutoRecoveryKindEnum
    attempts: int
    outcome: BlackBoxRecoveryOutcomeEnum
    last_utc: datetime.datetime | None | Unset = UNSET
    detail: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        kind = self.kind.value

        attempts = self.attempts

        outcome = self.outcome.value

        last_utc: None | str | Unset
        if isinstance(self.last_utc, Unset):
            last_utc = UNSET
        elif isinstance(self.last_utc, datetime.datetime):
            last_utc = utc_text(self.last_utc)
        else:
            last_utc = self.last_utc

        detail: None | str | Unset
        if isinstance(self.detail, Unset):
            detail = UNSET
        else:
            detail = self.detail

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Kind": kind,
                "Attempts": attempts,
                "Outcome": outcome,
            }
        )
        if last_utc is not UNSET:
            field_dict["LastUtc"] = last_utc
        if detail is not UNSET:
            field_dict["Detail"] = detail

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        kind = BlackBoxAutoRecoveryKindEnum(d.pop("Kind"))

        attempts = d.pop("Attempts")

        outcome = BlackBoxRecoveryOutcomeEnum(d.pop("Outcome"))

        def _parse_last_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                last_utc_type_0 = datetime.datetime.fromisoformat(data)

                return last_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        last_utc = _parse_last_utc(d.pop("LastUtc", UNSET))

        def _parse_detail(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        detail = _parse_detail(d.pop("Detail", UNSET))

        black_box_auto_recovery = cls(
            kind=kind,
            attempts=attempts,
            outcome=outcome,
            last_utc=last_utc,
            detail=detail,
        )

        black_box_auto_recovery.additional_properties = d
        return black_box_auto_recovery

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
