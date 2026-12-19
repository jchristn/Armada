from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.employee_track_record import EmployeeTrackRecord
    from ..models.finding_tally import FindingTally
    from ..models.reviewer_detection import ReviewerDetection
    from ..models.track_record_rate import TrackRecordRate


T = TypeVar("T", bound="EmployeeTrackRecordReport")

_WIRE_NAMES = camel_names(
    "EmployeeId",
    "EmployeeName",
    "Records",
    "Detection",
    "Findings",
    "Precision",
)


@_attrs_define
class EmployeeTrackRecordReport:
    """
    Attributes:
        employee_id (str):
        employee_name (str):
        records (list[EmployeeTrackRecord]):
        detection (list[ReviewerDetection]):
        findings (FindingTally):
        precision (TrackRecordRate):
    """

    employee_id: str
    employee_name: str
    records: list[EmployeeTrackRecord]
    detection: list[ReviewerDetection]
    findings: FindingTally
    precision: TrackRecordRate
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        employee_id = self.employee_id

        employee_name = self.employee_name

        records = []
        for records_item_data in self.records:
            records_item = records_item_data.to_dict()
            records.append(records_item)

        detection = []
        for detection_item_data in self.detection:
            detection_item = detection_item_data.to_dict()
            detection.append(detection_item)

        findings = self.findings.to_dict()

        precision = self.precision.to_dict()

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "EmployeeId": employee_id,
                "EmployeeName": employee_name,
                "Records": records,
                "Detection": detection,
                "Findings": findings,
                "Precision": precision,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.employee_track_record import EmployeeTrackRecord  # noqa: PLC0415
        from ..models.finding_tally import FindingTally  # noqa: PLC0415
        from ..models.reviewer_detection import ReviewerDetection  # noqa: PLC0415
        from ..models.track_record_rate import TrackRecordRate  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        employee_id = d.pop("EmployeeId")

        employee_name = d.pop("EmployeeName")

        records = []
        _records = d.pop("Records")
        for records_item_data in _records:
            records_item = EmployeeTrackRecord.from_dict(records_item_data)

            records.append(records_item)

        detection = []
        _detection = d.pop("Detection")
        for detection_item_data in _detection:
            detection_item = ReviewerDetection.from_dict(detection_item_data)

            detection.append(detection_item)

        findings = FindingTally.from_dict(d.pop("Findings"))

        precision = TrackRecordRate.from_dict(d.pop("Precision"))

        employee_track_record_report = cls(
            employee_id=employee_id,
            employee_name=employee_name,
            records=records,
            detection=detection,
            findings=findings,
            precision=precision,
        )

        employee_track_record_report.additional_properties = d
        return employee_track_record_report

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
