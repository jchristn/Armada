from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.employee_revision_origin_enum import EmployeeRevisionOriginEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.insight_comparison import InsightComparison
    from ..models.retune_trial import RetuneTrial


T = TypeVar("T", bound="RevisionEffect")

_WIRE_NAMES = camel_names(
    "EmployeeId",
    "EmployeeName",
    "Number",
    "RevisionId",
    "Origin",
    "AppliedUtc",
    "TimeZone",
    "Measures",
    "Trials",
    "Summary",
    "PreviousNumber",
    "PreviousRevisionId",
)


@_attrs_define
class RevisionEffect:
    """
    Attributes:
        employee_id (str):
        employee_name (str):
        number (int):
        revision_id (str):
        origin (EmployeeRevisionOriginEnum):
        applied_utc (datetime.datetime):
        time_zone (str):
        measures (list[InsightComparison]):
        trials (list[RetuneTrial]):
        summary (str):
        previous_number (int | None | Unset):
        previous_revision_id (None | str | Unset):
    """

    employee_id: str
    employee_name: str
    number: int
    revision_id: str
    origin: EmployeeRevisionOriginEnum
    applied_utc: datetime.datetime
    time_zone: str
    measures: list[InsightComparison]
    trials: list[RetuneTrial]
    summary: str
    previous_number: int | None | Unset = UNSET
    previous_revision_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        employee_id = self.employee_id

        employee_name = self.employee_name

        number = self.number

        revision_id = self.revision_id

        origin = self.origin.value

        applied_utc = utc_text(self.applied_utc)

        time_zone = self.time_zone

        measures = []
        for measures_item_data in self.measures:
            measures_item = measures_item_data.to_dict()
            measures.append(measures_item)

        trials = []
        for trials_item_data in self.trials:
            trials_item = trials_item_data.to_dict()
            trials.append(trials_item)

        summary = self.summary

        previous_number: int | None | Unset
        if isinstance(self.previous_number, Unset):
            previous_number = UNSET
        else:
            previous_number = self.previous_number

        previous_revision_id: None | str | Unset
        if isinstance(self.previous_revision_id, Unset):
            previous_revision_id = UNSET
        else:
            previous_revision_id = self.previous_revision_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "EmployeeId": employee_id,
                "EmployeeName": employee_name,
                "Number": number,
                "RevisionId": revision_id,
                "Origin": origin,
                "AppliedUtc": applied_utc,
                "TimeZone": time_zone,
                "Measures": measures,
                "Trials": trials,
                "Summary": summary,
            }
        )
        if previous_number is not UNSET:
            field_dict["PreviousNumber"] = previous_number
        if previous_revision_id is not UNSET:
            field_dict["PreviousRevisionId"] = previous_revision_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.insight_comparison import InsightComparison  # noqa: PLC0415
        from ..models.retune_trial import RetuneTrial  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        employee_id = d.pop("EmployeeId")

        employee_name = d.pop("EmployeeName")

        number = d.pop("Number")

        revision_id = d.pop("RevisionId")

        origin = EmployeeRevisionOriginEnum(d.pop("Origin"))

        applied_utc = datetime.datetime.fromisoformat(d.pop("AppliedUtc"))

        time_zone = d.pop("TimeZone")

        measures = []
        _measures = d.pop("Measures")
        for measures_item_data in _measures:
            measures_item = InsightComparison.from_dict(measures_item_data)

            measures.append(measures_item)

        trials = []
        _trials = d.pop("Trials")
        for trials_item_data in _trials:
            trials_item = RetuneTrial.from_dict(trials_item_data)

            trials.append(trials_item)

        summary = d.pop("Summary")

        def _parse_previous_number(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        previous_number = _parse_previous_number(d.pop("PreviousNumber", UNSET))

        def _parse_previous_revision_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        previous_revision_id = _parse_previous_revision_id(d.pop("PreviousRevisionId", UNSET))

        revision_effect = cls(
            employee_id=employee_id,
            employee_name=employee_name,
            number=number,
            revision_id=revision_id,
            origin=origin,
            applied_utc=applied_utc,
            time_zone=time_zone,
            measures=measures,
            trials=trials,
            summary=summary,
            previous_number=previous_number,
            previous_revision_id=previous_revision_id,
        )

        revision_effect.additional_properties = d
        return revision_effect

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
