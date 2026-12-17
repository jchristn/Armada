from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="UsageCaptureReceipt")

_WIRE_NAMES = camel_names(
    "Status",
    "JoinedExisting",
    "JobId",
    "NextEligibleUtc",
)


@_attrs_define
class UsageCaptureReceipt:
    """
    Attributes:
        status (str):
        joined_existing (bool):
        job_id (None | str | Unset):
        next_eligible_utc (datetime.datetime | None | Unset):
    """

    status: str
    joined_existing: bool
    job_id: None | str | Unset = UNSET
    next_eligible_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        status = self.status

        joined_existing = self.joined_existing

        job_id: None | str | Unset
        if isinstance(self.job_id, Unset):
            job_id = UNSET
        else:
            job_id = self.job_id

        next_eligible_utc: None | str | Unset
        if isinstance(self.next_eligible_utc, Unset):
            next_eligible_utc = UNSET
        elif isinstance(self.next_eligible_utc, datetime.datetime):
            next_eligible_utc = utc_text(self.next_eligible_utc)
        else:
            next_eligible_utc = self.next_eligible_utc

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Status": status,
                "JoinedExisting": joined_existing,
            }
        )
        if job_id is not UNSET:
            field_dict["JobId"] = job_id
        if next_eligible_utc is not UNSET:
            field_dict["NextEligibleUtc"] = next_eligible_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        status = d.pop("Status")

        joined_existing = d.pop("JoinedExisting")

        def _parse_job_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        job_id = _parse_job_id(d.pop("JobId", UNSET))

        def _parse_next_eligible_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                next_eligible_utc_type_0 = datetime.datetime.fromisoformat(data)

                return next_eligible_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        next_eligible_utc = _parse_next_eligible_utc(d.pop("NextEligibleUtc", UNSET))

        usage_capture_receipt = cls(
            status=status,
            joined_existing=joined_existing,
            job_id=job_id,
            next_eligible_utc=next_eligible_utc,
        )

        usage_capture_receipt.additional_properties = d
        return usage_capture_receipt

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
