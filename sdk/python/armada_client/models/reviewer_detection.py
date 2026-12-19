from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.duty_enum import DutyEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.track_record_rate import TrackRecordRate


T = TypeVar("T", bound="ReviewerDetection")

_WIRE_NAMES = camel_names(
    "EmployeeId",
    "Duty",
    "CaptainId",
    "ModelIdentity",
    "DefectiveChanges",
    "CleanChanges",
    "Unreviewed",
    "FalseFindings",
    "DetectionRate",
    "FalsePositiveRate",
    "FirstReviewUtc",
    "LastReviewUtc",
    "RevisionId",
)


@_attrs_define
class ReviewerDetection:
    """
    Attributes:
        employee_id (str):
        duty (DutyEnum):
        captain_id (str):
        model_identity (str):
        defective_changes (int):
        clean_changes (int):
        unreviewed (int):
        false_findings (int):
        detection_rate (TrackRecordRate):
        false_positive_rate (TrackRecordRate):
        first_review_utc (datetime.datetime):
        last_review_utc (datetime.datetime):
        revision_id (None | str | Unset):
    """

    employee_id: str
    duty: DutyEnum
    captain_id: str
    model_identity: str
    defective_changes: int
    clean_changes: int
    unreviewed: int
    false_findings: int
    detection_rate: TrackRecordRate
    false_positive_rate: TrackRecordRate
    first_review_utc: datetime.datetime
    last_review_utc: datetime.datetime
    revision_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        employee_id = self.employee_id

        duty = self.duty.value

        captain_id = self.captain_id

        model_identity = self.model_identity

        defective_changes = self.defective_changes

        clean_changes = self.clean_changes

        unreviewed = self.unreviewed

        false_findings = self.false_findings

        detection_rate = self.detection_rate.to_dict()

        false_positive_rate = self.false_positive_rate.to_dict()

        first_review_utc = utc_text(self.first_review_utc)

        last_review_utc = utc_text(self.last_review_utc)

        revision_id: None | str | Unset
        if isinstance(self.revision_id, Unset):
            revision_id = UNSET
        else:
            revision_id = self.revision_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "EmployeeId": employee_id,
                "Duty": duty,
                "CaptainId": captain_id,
                "ModelIdentity": model_identity,
                "DefectiveChanges": defective_changes,
                "CleanChanges": clean_changes,
                "Unreviewed": unreviewed,
                "FalseFindings": false_findings,
                "DetectionRate": detection_rate,
                "FalsePositiveRate": false_positive_rate,
                "FirstReviewUtc": first_review_utc,
                "LastReviewUtc": last_review_utc,
            }
        )
        if revision_id is not UNSET:
            field_dict["RevisionId"] = revision_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.track_record_rate import TrackRecordRate  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        employee_id = d.pop("EmployeeId")

        duty = DutyEnum(d.pop("Duty"))

        captain_id = d.pop("CaptainId")

        model_identity = d.pop("ModelIdentity")

        defective_changes = d.pop("DefectiveChanges")

        clean_changes = d.pop("CleanChanges")

        unreviewed = d.pop("Unreviewed")

        false_findings = d.pop("FalseFindings")

        detection_rate = TrackRecordRate.from_dict(d.pop("DetectionRate"))

        false_positive_rate = TrackRecordRate.from_dict(d.pop("FalsePositiveRate"))

        first_review_utc = datetime.datetime.fromisoformat(d.pop("FirstReviewUtc"))

        last_review_utc = datetime.datetime.fromisoformat(d.pop("LastReviewUtc"))

        def _parse_revision_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        revision_id = _parse_revision_id(d.pop("RevisionId", UNSET))

        reviewer_detection = cls(
            employee_id=employee_id,
            duty=duty,
            captain_id=captain_id,
            model_identity=model_identity,
            defective_changes=defective_changes,
            clean_changes=clean_changes,
            unreviewed=unreviewed,
            false_findings=false_findings,
            detection_rate=detection_rate,
            false_positive_rate=false_positive_rate,
            first_review_utc=first_review_utc,
            last_review_utc=last_review_utc,
            revision_id=revision_id,
        )

        reviewer_detection.additional_properties = d
        return reviewer_detection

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
