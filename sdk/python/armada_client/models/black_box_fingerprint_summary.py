from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.black_box_phase_enum import BlackBoxPhaseEnum
from ..models.black_box_step_enum import BlackBoxStepEnum
from ..models.mission_failure_kind_enum import MissionFailureKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="BlackBoxFingerprintSummary")

_WIRE_NAMES = camel_names(
    "Fingerprint",
    "Count",
    "OpenCount",
    "FirstSeenUtc",
    "LastSeenUtc",
    "Phase",
    "Step",
    "LatestEntryId",
    "FailureKind",
)


@_attrs_define
class BlackBoxFingerprintSummary:
    """
    Attributes:
        fingerprint (str):
        count (int):
        open_count (int):
        first_seen_utc (datetime.datetime):
        last_seen_utc (datetime.datetime):
        phase (BlackBoxPhaseEnum):
        step (BlackBoxStepEnum):
        latest_entry_id (None | str | Unset):
        failure_kind (MissionFailureKindEnum | None | Unset):
    """

    fingerprint: str
    count: int
    open_count: int
    first_seen_utc: datetime.datetime
    last_seen_utc: datetime.datetime
    phase: BlackBoxPhaseEnum
    step: BlackBoxStepEnum
    latest_entry_id: None | str | Unset = UNSET
    failure_kind: MissionFailureKindEnum | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        fingerprint = self.fingerprint

        count = self.count

        open_count = self.open_count

        first_seen_utc = utc_text(self.first_seen_utc)

        last_seen_utc = utc_text(self.last_seen_utc)

        phase = self.phase.value

        step = self.step.value

        latest_entry_id: None | str | Unset
        if isinstance(self.latest_entry_id, Unset):
            latest_entry_id = UNSET
        else:
            latest_entry_id = self.latest_entry_id

        failure_kind: None | str | Unset
        if isinstance(self.failure_kind, Unset):
            failure_kind = UNSET
        elif isinstance(self.failure_kind, MissionFailureKindEnum):
            failure_kind = self.failure_kind.value
        else:
            failure_kind = self.failure_kind

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Fingerprint": fingerprint,
                "Count": count,
                "OpenCount": open_count,
                "FirstSeenUtc": first_seen_utc,
                "LastSeenUtc": last_seen_utc,
                "Phase": phase,
                "Step": step,
            }
        )
        if latest_entry_id is not UNSET:
            field_dict["LatestEntryId"] = latest_entry_id
        if failure_kind is not UNSET:
            field_dict["FailureKind"] = failure_kind

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        fingerprint = d.pop("Fingerprint")

        count = d.pop("Count")

        open_count = d.pop("OpenCount")

        first_seen_utc = datetime.datetime.fromisoformat(d.pop("FirstSeenUtc"))

        last_seen_utc = datetime.datetime.fromisoformat(d.pop("LastSeenUtc"))

        phase = BlackBoxPhaseEnum(d.pop("Phase"))

        step = BlackBoxStepEnum(d.pop("Step"))

        def _parse_latest_entry_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        latest_entry_id = _parse_latest_entry_id(d.pop("LatestEntryId", UNSET))

        def _parse_failure_kind(data: object) -> MissionFailureKindEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                failure_kind_type_0 = MissionFailureKindEnum(data)

                return failure_kind_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(MissionFailureKindEnum | None | Unset, data)

        failure_kind = _parse_failure_kind(d.pop("FailureKind", UNSET))

        black_box_fingerprint_summary = cls(
            fingerprint=fingerprint,
            count=count,
            open_count=open_count,
            first_seen_utc=first_seen_utc,
            last_seen_utc=last_seen_utc,
            phase=phase,
            step=step,
            latest_entry_id=latest_entry_id,
            failure_kind=failure_kind,
        )

        black_box_fingerprint_summary.additional_properties = d
        return black_box_fingerprint_summary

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
