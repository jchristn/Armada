from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="GatePipelineResult")

_WIRE_NAMES = camel_names(
    "Pipeline",
    "Status",
    "Passed",
    "Failed",
    "CouldNotRun",
    "PendingEvaluation",
    "RunId",
)


@_attrs_define
class GatePipelineResult:
    """
    Attributes:
        pipeline (str):
        status (str):
        passed (int):
        failed (int):
        could_not_run (int):
        pending_evaluation (int):
        run_id (None | str | Unset):
    """

    pipeline: str
    status: str
    passed: int
    failed: int
    could_not_run: int
    pending_evaluation: int
    run_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        pipeline = self.pipeline

        status = self.status

        passed = self.passed

        failed = self.failed

        could_not_run = self.could_not_run

        pending_evaluation = self.pending_evaluation

        run_id: None | str | Unset
        if isinstance(self.run_id, Unset):
            run_id = UNSET
        else:
            run_id = self.run_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Pipeline": pipeline,
                "Status": status,
                "Passed": passed,
                "Failed": failed,
                "CouldNotRun": could_not_run,
                "PendingEvaluation": pending_evaluation,
            }
        )
        if run_id is not UNSET:
            field_dict["RunId"] = run_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        pipeline = d.pop("Pipeline")

        status = d.pop("Status")

        passed = d.pop("Passed")

        failed = d.pop("Failed")

        could_not_run = d.pop("CouldNotRun")

        pending_evaluation = d.pop("PendingEvaluation")

        def _parse_run_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        run_id = _parse_run_id(d.pop("RunId", UNSET))

        gate_pipeline_result = cls(
            pipeline=pipeline,
            status=status,
            passed=passed,
            failed=failed,
            could_not_run=could_not_run,
            pending_evaluation=pending_evaluation,
            run_id=run_id,
        )

        gate_pipeline_result.additional_properties = d
        return gate_pipeline_result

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
