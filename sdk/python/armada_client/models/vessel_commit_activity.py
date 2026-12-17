from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.vessel_commit_activity_day import VesselCommitActivityDay


T = TypeVar("T", bound="VesselCommitActivity")

_WIRE_NAMES = camel_names(
    "VesselId",
    "Branch",
    "From",
    "To",
    "UtcOffsetMinutes",
    "Days",
    "TotalCommits",
    "MaxDayCount",
    "FirstCommitUtc",
    "LastCommitUtc",
    "Error",
)


@_attrs_define
class VesselCommitActivity:
    """
    Attributes:
        vessel_id (str):
        branch (str):
        from_ (str):
        to (str):
        utc_offset_minutes (int):
        days (list[VesselCommitActivityDay]):
        total_commits (int):
        max_day_count (int):
        first_commit_utc (datetime.datetime | None | Unset):
        last_commit_utc (datetime.datetime | None | Unset):
        error (None | str | Unset):
    """

    vessel_id: str
    branch: str
    from_: str
    to: str
    utc_offset_minutes: int
    days: list[VesselCommitActivityDay]
    total_commits: int
    max_day_count: int
    first_commit_utc: datetime.datetime | None | Unset = UNSET
    last_commit_utc: datetime.datetime | None | Unset = UNSET
    error: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        vessel_id = self.vessel_id

        branch = self.branch

        from_ = self.from_

        to = self.to

        utc_offset_minutes = self.utc_offset_minutes

        days = []
        for days_item_data in self.days:
            days_item = days_item_data.to_dict()
            days.append(days_item)

        total_commits = self.total_commits

        max_day_count = self.max_day_count

        first_commit_utc: None | str | Unset
        if isinstance(self.first_commit_utc, Unset):
            first_commit_utc = UNSET
        elif isinstance(self.first_commit_utc, datetime.datetime):
            first_commit_utc = utc_text(self.first_commit_utc)
        else:
            first_commit_utc = self.first_commit_utc

        last_commit_utc: None | str | Unset
        if isinstance(self.last_commit_utc, Unset):
            last_commit_utc = UNSET
        elif isinstance(self.last_commit_utc, datetime.datetime):
            last_commit_utc = utc_text(self.last_commit_utc)
        else:
            last_commit_utc = self.last_commit_utc

        error: None | str | Unset
        if isinstance(self.error, Unset):
            error = UNSET
        else:
            error = self.error

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "VesselId": vessel_id,
                "Branch": branch,
                "From": from_,
                "To": to,
                "UtcOffsetMinutes": utc_offset_minutes,
                "Days": days,
                "TotalCommits": total_commits,
                "MaxDayCount": max_day_count,
            }
        )
        if first_commit_utc is not UNSET:
            field_dict["FirstCommitUtc"] = first_commit_utc
        if last_commit_utc is not UNSET:
            field_dict["LastCommitUtc"] = last_commit_utc
        if error is not UNSET:
            field_dict["Error"] = error

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.vessel_commit_activity_day import VesselCommitActivityDay  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        vessel_id = d.pop("VesselId")

        branch = d.pop("Branch")

        from_ = d.pop("From")

        to = d.pop("To")

        utc_offset_minutes = d.pop("UtcOffsetMinutes")

        days = []
        _days = d.pop("Days")
        for days_item_data in _days:
            days_item = VesselCommitActivityDay.from_dict(days_item_data)

            days.append(days_item)

        total_commits = d.pop("TotalCommits")

        max_day_count = d.pop("MaxDayCount")

        def _parse_first_commit_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                first_commit_utc_type_0 = datetime.datetime.fromisoformat(data)

                return first_commit_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        first_commit_utc = _parse_first_commit_utc(d.pop("FirstCommitUtc", UNSET))

        def _parse_last_commit_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                last_commit_utc_type_0 = datetime.datetime.fromisoformat(data)

                return last_commit_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        last_commit_utc = _parse_last_commit_utc(d.pop("LastCommitUtc", UNSET))

        def _parse_error(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        error = _parse_error(d.pop("Error", UNSET))

        vessel_commit_activity = cls(
            vessel_id=vessel_id,
            branch=branch,
            from_=from_,
            to=to,
            utc_offset_minutes=utc_offset_minutes,
            days=days,
            total_commits=total_commits,
            max_day_count=max_day_count,
            first_commit_utc=first_commit_utc,
            last_commit_utc=last_commit_utc,
            error=error,
        )

        vessel_commit_activity.additional_properties = d
        return vessel_commit_activity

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
