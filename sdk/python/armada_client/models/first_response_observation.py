from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="FirstResponseObservation")

_WIRE_NAMES = camel_names(
    "SubjectId",
    "SubjectKind",
    "Window",
    "Samples",
    "ComputedUtc",
    "P50Ms",
    "P95Ms",
    "MaxMs",
)


@_attrs_define
class FirstResponseObservation:
    """
    Attributes:
        subject_id (str):
        subject_kind (str):
        window (int):
        samples (int):
        computed_utc (datetime.datetime):
        p50_ms (int | None | Unset):
        p95_ms (int | None | Unset):
        max_ms (int | None | Unset):
    """

    subject_id: str
    subject_kind: str
    window: int
    samples: int
    computed_utc: datetime.datetime
    p50_ms: int | None | Unset = UNSET
    p95_ms: int | None | Unset = UNSET
    max_ms: int | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        subject_id = self.subject_id

        subject_kind = self.subject_kind

        window = self.window

        samples = self.samples

        computed_utc = utc_text(self.computed_utc)

        p50_ms: int | None | Unset
        if isinstance(self.p50_ms, Unset):
            p50_ms = UNSET
        else:
            p50_ms = self.p50_ms

        p95_ms: int | None | Unset
        if isinstance(self.p95_ms, Unset):
            p95_ms = UNSET
        else:
            p95_ms = self.p95_ms

        max_ms: int | None | Unset
        if isinstance(self.max_ms, Unset):
            max_ms = UNSET
        else:
            max_ms = self.max_ms

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "SubjectId": subject_id,
                "SubjectKind": subject_kind,
                "Window": window,
                "Samples": samples,
                "ComputedUtc": computed_utc,
            }
        )
        if p50_ms is not UNSET:
            field_dict["P50Ms"] = p50_ms
        if p95_ms is not UNSET:
            field_dict["P95Ms"] = p95_ms
        if max_ms is not UNSET:
            field_dict["MaxMs"] = max_ms

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        subject_id = d.pop("SubjectId")

        subject_kind = d.pop("SubjectKind")

        window = d.pop("Window")

        samples = d.pop("Samples")

        computed_utc = datetime.datetime.fromisoformat(d.pop("ComputedUtc"))

        def _parse_p50_ms(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        p50_ms = _parse_p50_ms(d.pop("P50Ms", UNSET))

        def _parse_p95_ms(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        p95_ms = _parse_p95_ms(d.pop("P95Ms", UNSET))

        def _parse_max_ms(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_ms = _parse_max_ms(d.pop("MaxMs", UNSET))

        first_response_observation = cls(
            subject_id=subject_id,
            subject_kind=subject_kind,
            window=window,
            samples=samples,
            computed_utc=computed_utc,
            p50_ms=p50_ms,
            p95_ms=p95_ms,
            max_ms=max_ms,
        )

        first_response_observation.additional_properties = d
        return first_response_observation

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
