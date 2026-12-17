from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="GatePipelineResultInput")

_WIRE_NAMES = camel_names(
    "Pipeline",
    "RunId",
    "Status",
    "Passed",
    "Failed",
    "CouldNotRun",
    "PendingEvaluation",
)


@_attrs_define
class GatePipelineResultInput:
    """
    Attributes:
        pipeline (str | Unset):
        run_id (None | str | Unset):
        status (str | Unset):
        passed (int | Unset):
        failed (int | Unset):
        could_not_run (int | Unset):
        pending_evaluation (int | Unset):
    """

    pipeline: str | Unset = UNSET
    run_id: None | str | Unset = UNSET
    status: str | Unset = UNSET
    passed: int | Unset = UNSET
    failed: int | Unset = UNSET
    could_not_run: int | Unset = UNSET
    pending_evaluation: int | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        pipeline = self.pipeline

        run_id: None | str | Unset
        if isinstance(self.run_id, Unset):
            run_id = UNSET
        else:
            run_id = self.run_id

        status = self.status

        passed = self.passed

        failed = self.failed

        could_not_run = self.could_not_run

        pending_evaluation = self.pending_evaluation

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if pipeline is not UNSET:
            field_dict["Pipeline"] = pipeline
        if run_id is not UNSET:
            field_dict["RunId"] = run_id
        if status is not UNSET:
            field_dict["Status"] = status
        if passed is not UNSET:
            field_dict["Passed"] = passed
        if failed is not UNSET:
            field_dict["Failed"] = failed
        if could_not_run is not UNSET:
            field_dict["CouldNotRun"] = could_not_run
        if pending_evaluation is not UNSET:
            field_dict["PendingEvaluation"] = pending_evaluation

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        pipeline = d.pop("Pipeline", UNSET)

        def _parse_run_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        run_id = _parse_run_id(d.pop("RunId", UNSET))

        status = d.pop("Status", UNSET)

        passed = d.pop("Passed", UNSET)

        failed = d.pop("Failed", UNSET)

        could_not_run = d.pop("CouldNotRun", UNSET)

        pending_evaluation = d.pop("PendingEvaluation", UNSET)

        gate_pipeline_result_input = cls(
            pipeline=pipeline,
            run_id=run_id,
            status=status,
            passed=passed,
            failed=failed,
            could_not_run=could_not_run,
            pending_evaluation=pending_evaluation,
        )

        gate_pipeline_result_input.additional_properties = d
        return gate_pipeline_result_input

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
